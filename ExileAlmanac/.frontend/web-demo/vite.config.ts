import { defineConfig, mergeConfig } from 'vite';
import { fileURLToPath } from 'node:url';
import almanac from '../vite.config.ts';

const here = (path: string) => fileURLToPath(new URL(path, import.meta.url));

// The same frontend with a stand-in for the server, published with the website by .github/workflows/pages.yml.
export default mergeConfig(almanac, defineConfig({
    root: here('./'),
    base: '/exile-almanac/demo/',
    publicDir: here('../../../demo/web/public'),
    build: { outDir: here('../../../site/demo'), minify: true }
}));
