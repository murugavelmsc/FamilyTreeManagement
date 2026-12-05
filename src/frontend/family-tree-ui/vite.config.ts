import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    host: true
  },
  build: {
    rollupOptions: {
      output: {
        manualChunks(id) {
          if (!id.includes('/node_modules/')) return;
          if (id.includes('/node_modules/@mui/icons-material/')) return 'mui-icons';
          if (id.includes('/node_modules/@mui/')) return 'mui-core';
          if (id.includes('/node_modules/@emotion/')) return 'emotion';
          if (
            id.includes('/node_modules/react/')
            || id.includes('/node_modules/react-dom/')
            || id.includes('/node_modules/scheduler/')
          ) return 'react-vendor';
        }
      }
    }
  }
});
