export const config = {
  apiUrl: (import.meta.env.VITE_API_URL as string | undefined)?.replace(/\/$/, '') || 'http://localhost:5128',
  apiKey: (import.meta.env.VITE_API_KEY as string | undefined) ?? '',
}
