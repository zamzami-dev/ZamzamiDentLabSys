import { createSlice, PayloadAction } from '@reduxjs/toolkit'

interface UIState {
  isModalOpen: boolean
  modalContent: string | null
  toastMessage: string | null
  toastType: 'success' | 'error' | 'warning' | 'info'
}

const initialState: UIState = {
  isModalOpen: false,
  modalContent: null,
  toastMessage: null,
  toastType: 'info',
}

const uiSlice = createSlice({
  name: 'ui',
  initialState,
  reducers: {
    openModal: (state, action: PayloadAction<string>) => {
      state.isModalOpen = true
      state.modalContent = action.payload
    },
    closeModal: (state) => {
      state.isModalOpen = false
      state.modalContent = null
    },
    showToast: (state, action: PayloadAction<{ message: string; type: 'success' | 'error' | 'warning' | 'info' }>) => {
      state.toastMessage = action.payload.message
      state.toastType = action.payload.type
    },
    clearToast: (state) => {
      state.toastMessage = null
    },
  },
})

export const { openModal, closeModal, showToast, clearToast } = uiSlice.actions
export default uiSlice.reducer