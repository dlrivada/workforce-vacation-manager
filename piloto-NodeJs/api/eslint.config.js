// ESLint flat config for Node + TypeScript (API)
import js from '@eslint/js';
import tsParser from '@typescript-eslint/parser';
import ts from '@typescript-eslint/eslint-plugin';
import prettier from 'eslint-plugin-prettier';
import security from 'eslint-plugin-security';
import noSecrets from 'eslint-plugin-no-secrets';
import globals from 'globals';

export default [
  // API source files (Node environment)
  {
    files: ['**/*.{ts,js}'],
    ignores: ['dist/**', 'node_modules/**', 'tests/**'],
    languageOptions: {
      ecmaVersion: 'latest',
      sourceType: 'module',
      parser: tsParser,
      globals: {
        ...globals.node,
        process: 'readonly',
        __dirname: 'readonly',
      },
    },
    plugins: {
      '@typescript-eslint': ts,
      prettier,
      security,
      'no-secrets': noSecrets,
    },
    rules: {
      ...js.configs.recommended.rules,
      ...ts.configs.recommended.rules,
      '@typescript-eslint/no-explicit-any': 'off',
      '@typescript-eslint/no-unused-vars': 'warn',
      'no-secrets/no-secrets': 'off',
      'security/detect-hardcoded-secrets': 'off',
      'security/detect-possible-timing-attacks': 'off',
      'prettier/prettier': [
        'warn',
        { singleQuote: true, semi: true, printWidth: 100, trailingComma: 'es5' },
      ],
    },
  },
  // Test files (Jest globals)
  {
    files: ['tests/**/*.ts', '**/*.test.ts'],
    ignores: ['node_modules/**', 'dist/**'],
    languageOptions: {
      ecmaVersion: 'latest',
      sourceType: 'module',
      parser: tsParser,
      globals: {
        ...globals.node,
        ...globals.jest,
      },
    },
    plugins: {
      '@typescript-eslint': ts,
      prettier,
    },
    rules: {
      ...js.configs.recommended.rules,
      ...ts.configs.recommended.rules,
      '@typescript-eslint/no-explicit-any': 'off',
      '@typescript-eslint/no-unused-vars': 'warn',
      'prettier/prettier': [
        'warn',
        { singleQuote: true, semi: true, printWidth: 100, trailingComma: 'es5' },
      ],
    },
  },
];
