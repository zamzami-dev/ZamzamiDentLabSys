import { useAppSelector } from './useRedux'

export const useAuth = () => {
  const { user, token, isAuthenticated } = useAppSelector((state) => state.auth)

  const hasPermission = (permission: string) => {
    if (!user) return false
    if (user.role === 'SysAdmin') return true
    return user.permissions.includes(permission) || user.permissions.includes('*')
  }

  const hasRole = (roles: string[]) => {
    if (!user) return false
    return roles.includes(user.role)
  }

  return { user, token, isAuthenticated, hasPermission, hasRole }
}