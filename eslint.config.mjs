import js from '@eslint/js';
import globals from 'globals';
import tseslint from 'typescript-eslint';

export default tseslint.config(
  {
    ignores: [
      'dist/**',
      'node_modules/**',
      'playwright-report/**',
      'test-results/**',
      'unpack.mjs',
      'docs/reference/**',
    ],
  },
  js.configs.recommended,
  ...tseslint.configs.strict,
  {
    files: ['tools/**/*.mjs', '*.mjs'],
    languageOptions: {
      globals: {
        ...globals.node,
      },
    },
  },
  {
    files: ['src/**/*.ts', 'tools/**/*.ts', 'tests/**/*.ts', '*.ts'],
    languageOptions: {
      globals: {
        ...globals.browser,
        ...globals.node,
      },
    },
    rules: {
      '@typescript-eslint/no-explicit-any': 'error',
    },
  },
  {
    files: ['src/**/*.ts'],
    rules: {
      'max-lines': ['error', { max: 300, skipBlankLines: false, skipComments: false }],
      'max-lines-per-function': ['error', { max: 60, skipBlankLines: true, skipComments: true }],
      'no-restricted-globals': [
        'error',
        { name: 'fetch', message: 'Runtime network requests are forbidden in src/.' },
        { name: 'XMLHttpRequest', message: 'Runtime network requests are forbidden in src/.' },
        { name: 'WebSocket', message: 'Runtime network requests are forbidden in src/.' },
        { name: 'EventSource', message: 'Runtime network requests are forbidden in src/.' },
      ],
      'no-restricted-properties': [
        'error',
        { object: 'navigator', property: 'sendBeacon', message: 'Runtime network requests are forbidden in src/.' },
      ],
    },
  },
  {
    files: ['src/core/**/*.ts'],
    rules: {
      'no-restricted-properties': [
        'error',
        { object: 'Math', property: 'random', message: 'Use seeded PRNG in src/core.' },
        { object: 'Date', property: 'now', message: 'Pass timestamps into src/core instead of Date.now().' },
        { object: 'navigator', property: 'sendBeacon', message: 'No browser APIs in src/core.' },
      ],
      'no-restricted-syntax': [
        'error',
        {
          selector: 'NewExpression[callee.name="Date"]',
          message: 'Do not construct Date in deterministic src/core.',
        },
      ],
      'no-restricted-globals': [
        'error',
        { name: 'window', message: 'No DOM access in src/core.' },
        { name: 'document', message: 'No DOM access in src/core.' },
        { name: 'navigator', message: 'No browser globals in src/core.' },
        { name: 'localStorage', message: 'No storage globals in src/core.' },
        { name: 'sessionStorage', message: 'No storage globals in src/core.' },
        { name: 'indexedDB', message: 'No storage globals in src/core.' },
        { name: 'setTimeout', message: 'No timers in src/core.' },
        { name: 'setInterval', message: 'No timers in src/core.' },
        { name: 'requestAnimationFrame', message: 'No animation timers in src/core.' },
        { name: 'fetch', message: 'No network APIs in src/core.' },
        { name: 'XMLHttpRequest', message: 'No network APIs in src/core.' },
        { name: 'WebSocket', message: 'No network APIs in src/core.' },
        { name: 'EventSource', message: 'No network APIs in src/core.' },
      ],
      'no-restricted-imports': [
        'error',
        {
          patterns: ['phaser', 'phaser/*', 'idb', 'virtual:pwa-register', '../game*', '../ui*', '../save*'],
        },
      ],
    },
  },
);
