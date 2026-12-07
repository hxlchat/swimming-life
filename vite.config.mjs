import { defineConfig } from 'vite';
import { resolve } from 'node:path';
export default defineConfig({
  base: './', publicDir: false,
  build: {
    target: 'es2022',
    rollupOptions: { input: {
      index: resolve('index.html'),
      conbini: resolve('conbini.html'),
      rush: resolve('conbini-rush/index.html'),
    } },
    outDir: 'dist', emptyOutDir: true,
  },
  server: { host: '0.0.0.0' },
});
