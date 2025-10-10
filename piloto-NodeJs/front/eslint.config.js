// ESLint flat config for React + TypeScript (Vite)
import js from '@eslint/js';
import react from 'eslint-plugin-react';
import tsParser from '@typescript-eslint/parser';
import ts from '@typescript-eslint/eslint-plugin';
import prettier from 'eslint-plugin-prettier';
import security from 'eslint-plugin-security';
import noSecrets from 'eslint-plugin-no-secrets';

export default [
  {
    files: ['**/*.{ts,tsx,js,jsx}'],
    ignores: ['dist/**', 'build/**', 'node_modules/**'],
    languageOptions: {
      ecmaVersion: 'latest',
      sourceType: 'module',
      parser: tsParser,
      globals: {
        window: 'readonly',
        document: 'readonly',
        crypto: 'readonly',
        navigator: 'readonly',
        fetch: 'readonly',
      },
    },
    plugins: {
      react,
      '@typescript-eslint': ts,
      prettier,
      security,
      'no-secrets': noSecrets,
    },
    settings: { react: { version: 'detect' } },
    rules: {
      ...js.configs.recommended.rules,
      ...react.configs.recommended.rules,
      ...ts.configs.recommended.rules,
      'react/prop-types': 'off',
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
];
