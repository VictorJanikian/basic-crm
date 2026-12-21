using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BasicCrm.Infrastructure.Persistence;
using BasicCrm.Service.Abstractions;
using BasicCrm.Service.Backups;
using BasicCrm.Service.Common;
using Google;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Requests;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Util.Store;

namespace BasicCrm.Infrastructure.Backups;

/// <summary>
/// Conexão com o Google Drive no modelo "app para computador": o usuário cria a própria credencial OAuth
/// no Google Cloud e o token fica só nesta máquina, fora do banco (e, portanto, fora dos backups).
/// </summary>
public sealed class GoogleDriveAccount(DatabaseOptions options, IClock clock) : IGoogleDriveAccount
{
    private const string UserId = "basic-crm";
    private const string ApplicationName = "Basic CRM";
    private static readonly TimeSpan AuthorizationLifetime = TimeSpan.FromMinutes(15);

    private readonly string _folder = Path.Combine(options.DataDirectory, "google");
    private readonly ConcurrentDictionary<string, PendingAuthorization> _pending = new();
    private string? _cachedEmail;

    private string ClientSecretsPath => Path.Combine(_folder, "client_secret.json");
    private string TokenFolder => Path.Combine(_folder, "token");

    public async Task<GoogleDriveStatusDto> GetStatusAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(ClientSecretsPath)) return new GoogleDriveStatusDto(false, false, null, null);

        var flow = CreateFlow();
        if (await flow.LoadTokenAsync(UserId, cancellationToken) is null) return new GoogleDriveStatusDto(true, false, null, null);
        if (_cachedEmail is not null) return new GoogleDriveStatusDto(true, true, _cachedEmail, null);

        try
        {
            using var drive = await CreateDriveServiceAsync(cancellationToken);
            var about = drive.About.Get();
            about.Fields = "user(emailAddress)";
            _cachedEmail = (await about.ExecuteAsync(cancellationToken)).User?.EmailAddress;
            return new GoogleDriveStatusDto(true, true, _cachedEmail, null);
        }
        catch (TokenResponseException)
        {
            return new GoogleDriveStatusDto(true, false, null, "A autorização do Google expirou ou foi revogada. Conecte de novo.");
        }
        catch (Exception exception) when (exception is HttpRequestException or GoogleApiException)
        {
            return new GoogleDriveStatusDto(true, true, null, $"Não foi possível falar com o Google agora: {exception.Message}");
        }
    }

    public async Task SaveClientSecretsAsync(string clientSecretsJson, CancellationToken cancellationToken)
    {
        EnsureIsDesktopClient(clientSecretsJson);

        Directory.CreateDirectory(_folder);
        await DeleteTokenAsync();
        await File.WriteAllTextAsync(ClientSecretsPath, clientSecretsJson, cancellationToken);
    }

    public async Task RemoveClientSecretsAsync(CancellationToken cancellationToken)
    {
        await DisconnectAsync(cancellationToken);
        File.Delete(ClientSecretsPath);
    }

    public Task<string> StartAuthorizationAsync(string redirectUri, CancellationToken cancellationToken)
    {
        if (!File.Exists(ClientSecretsPath))
            throw new BusinessRuleException("Envie primeiro o arquivo da credencial do Google.");

        var request = (GoogleAuthorizationCodeRequestUrl)CreateFlow().CreateAuthorizationCodeRequest(redirectUri, out var codeVerifier);
        request.State = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        request.AccessType = "offline";
        request.Prompt = "consent";

        RemoveExpiredAuthorizations();
        _pending[request.State] = new PendingAuthorization(codeVerifier, redirectUri, clock.UtcNow + AuthorizationLifetime);
        return Task.FromResult(request.Build().AbsoluteUri);
    }

    public async Task CompleteAuthorizationAsync(string state, string code, CancellationToken cancellationToken)
    {
        RemoveExpiredAuthorizations();
        if (!_pending.TryRemove(state, out var pending))
            throw new BusinessRuleException("Esta autorização expirou ou não foi iniciada por aqui. Clique em “Conectar” de novo.");

        await CreateFlow().ExchangeCodeForTokenAsync(UserId, code, pending.CodeVerifier, pending.RedirectUri, cancellationToken);
        _cachedEmail = null;
    }

    public async Task DisconnectAsync(CancellationToken cancellationToken)
    {
        if (File.Exists(ClientSecretsPath))
        {
            var flow = CreateFlow();
            var token = await flow.LoadTokenAsync(UserId, cancellationToken);
            if (token is not null)
            {
                try
                {
                    await flow.RevokeTokenAsync(UserId, token.RefreshToken ?? token.AccessToken, cancellationToken);
                }
                catch (Exception exception) when (exception is TokenResponseException or HttpRequestException)
                {
                    // O token pode já ter sido revogado pelo próprio usuário na conta Google; basta apagá-lo daqui.
                }
            }
        }

        await DeleteTokenAsync();
    }

    public async Task<DriveService> CreateDriveServiceAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(ClientSecretsPath)) throw new BusinessRuleException("O Google Drive não está configurado.");

        var flow = CreateFlow();
        var token = await flow.LoadTokenAsync(UserId, cancellationToken)
            ?? throw new BusinessRuleException("O Google Drive não está conectado.");

        return new DriveService(new BaseClientService.Initializer
        {
            HttpClientInitializer = new UserCredential(flow, UserId, token),
            ApplicationName = ApplicationName,
        });
    }

    private PkceGoogleAuthorizationCodeFlow CreateFlow()
    {
        using var stream = File.OpenRead(ClientSecretsPath);
        return new PkceGoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
        {
            ClientSecrets = GoogleClientSecrets.FromStream(stream).Secrets,
            Scopes = [DriveService.Scope.DriveFile],
            DataStore = new FileDataStore(TokenFolder, fullPath: true),
        });
    }

    private async Task DeleteTokenAsync()
    {
        _cachedEmail = null;
        if (Directory.Exists(TokenFolder)) await new FileDataStore(TokenFolder, fullPath: true).ClearAsync();
    }

    private void RemoveExpiredAuthorizations()
    {
        foreach (var (state, pending) in _pending)
        {
            if (pending.ExpiresAt < clock.UtcNow) _pending.TryRemove(state, out _);
        }
    }

    private static void EnsureIsDesktopClient(string clientSecretsJson)
    {
        try
        {
            using var document = JsonDocument.Parse(clientSecretsJson);
            if (!document.RootElement.TryGetProperty("installed", out var installed))
                throw new BusinessRuleException("Esta credencial não é do tipo “App para computador”. Crie uma desse tipo no Google Cloud.");
            if (!installed.TryGetProperty("client_id", out _) || !installed.TryGetProperty("client_secret", out _))
                throw new BusinessRuleException("O arquivo não tem o client_id e o client_secret da credencial.");

            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(clientSecretsJson));
            GoogleClientSecrets.FromStream(stream);
        }
        catch (JsonException)
        {
            throw new BusinessRuleException("O arquivo enviado não é o JSON da credencial do Google.");
        }
    }

    private sealed record PendingAuthorization(string CodeVerifier, string RedirectUri, DateTime ExpiresAt);
}
