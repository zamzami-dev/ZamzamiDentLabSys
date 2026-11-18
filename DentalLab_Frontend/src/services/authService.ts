import api from './api'

export const authService = {
  login: (username: string, password: string, labId?: number) =>
    api.post('/auth/login', { username, password, labId }).then((res) => res.data),

  refresh: (refreshToken: string) =>
    api.post('/auth/refresh', { refreshToken }).then((res) => res.data),
}