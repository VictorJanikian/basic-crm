import { useParams } from 'react-router'

export function useProjectIdParam() {
  const { projectId } = useParams()
  return Number(projectId)
}
