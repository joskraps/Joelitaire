import { configureStore } from '@reduxjs/toolkit'
import { api } from './api'

export function createAppStore() {
  return configureStore({
    reducer: { [api.reducerPath]: api.reducer },
    middleware: (getDefaultMiddleware) => getDefaultMiddleware().concat(api.middleware),
  })
}

export type AppDispatch = ReturnType<typeof createAppStore>['dispatch']
