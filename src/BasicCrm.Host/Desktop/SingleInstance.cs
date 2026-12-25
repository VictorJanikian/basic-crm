namespace BasicCrm.Host.Desktop;

/// <summary>
/// Só uma cópia do Basic CRM roda por usuário: abrir o atalho de novo apenas mostra a tela, e o backup
/// agendado fica quieto enquanto o programa está aberto, porque o próprio programa já faz os backups.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private const string MutexName = @"Local\BasicCrm.SingleInstance";

    private readonly Mutex mutex;

    public bool IsOwner { get; }

    private SingleInstance(Mutex mutex, bool isOwner)
    {
        this.mutex = mutex;
        IsOwner = isOwner;
    }

    public static SingleInstance Acquire()
    {
        var mutex = new Mutex(initiallyOwned: false, MutexName, out var createdNew);
        return new SingleInstance(mutex, createdNew);
    }

    public static bool IsRunning()
    {
        if (!Mutex.TryOpenExisting(MutexName, out var existing)) return false;
        existing.Dispose();
        return true;
    }

    // Fechar o handle basta: o Windows destrói o mutex quando o último handle é fechado.
    public void Dispose() => mutex.Dispose();
}
