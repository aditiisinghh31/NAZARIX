import { writeFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const raw = (process.env.NAZARIX_API_BASE_URL || '').trim().replace(/\/+$/, '');
if (!raw) {
  console.log('NAZARIX_API_BASE_URL not set; keeping default same-origin environment.ts');
  process.exit(0);
}

const hasScheme = /^https?:\/\//i.test(raw);
const isLocal = /^(localhost|127\.0\.0\.1)(:|\/|$)/i.test(raw);
const apiBaseUrl = hasScheme ? raw : `${isLocal ? 'http' : 'https'}://${raw}`;

const scriptDir = dirname(fileURLToPath(import.meta.url));
const envPath = resolve(scriptDir, '../src/environments/environment.ts');
const content = `export const environment = {\n  production: true,\n  apiBaseUrl: ${JSON.stringify(apiBaseUrl)}\n};\n`;

writeFileSync(envPath, content, 'utf8');
console.log(`Configured production apiBaseUrl -> ${apiBaseUrl}`);
