import { createSlice, PayloadAction } from '@reduxjs/toolkit'

interface SettingsState {
  language: string
  theme: 'light' | 'dark'
  sidebarCollapsed: boolean
  notificationsEnabled: boolean
}

const initialState: SettingsState = {
  language: localStorage.getItem('language') || 'ar',
  theme: (localStorage.getItem('theme') as 'light' | 'dark') || 'light',
  sidebarCollapsed: localStorage.getItem('sidebarCollapsed') === 'true',
  notificationsEnabled: localStorage.getItem('notificationsEnabled') !== 'false',
}

const settingsSlice = createSlice({
  name: 'settings',
  initialState,
  reducers: {
    setLanguage: (state, action: PayloadAction<string>) => {
      state.language = action.payload
      localStorage.setItem('language', action.payload)
    },
    toggleTheme: (state) => {
      state.theme = state.theme === 'light' ? 'dark' : 'light'
      localStorage.setItem('theme', state.theme)
    },
    toggleSidebar: (state) => {
      state.sidebarCollapsed = !state.sidebarCollapsed
      localStorage.setItem('sidebarCollapsed', state.sidebarCollapsed.toString())
    },
    toggleNotifications: (state) => {
      state.notificationsEnabled = !state.notificationsEnabled
      localStorage.setItem('notificationsEnabled', state.notificationsEnabled.toString())
    },
  },
})

export const { setLanguage, toggleTheme, toggleSidebar, toggleNotifications } = settingsSlice.actions
export default settingsSlice.reducer