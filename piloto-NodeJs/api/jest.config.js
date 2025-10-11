export default {
  preset: 'ts-jest/presets/default-esm',
  testEnvironment: 'node',
  extensionsToTreatAsEsm: ['.ts'],
  moduleNameMapper: {
    '^(\\.{1,2}/.*)\\.js$': '$1',
  },
  transform: {
    '^.+\\.tsx?$': [
      'ts-jest',
      {
        useESM: true,
        tsconfig: 'tsconfig.test.json',
      },
    ],
  },
  testMatch: ['**/tests/**/*.test.ts', '**/__tests__/**/*.ts'],
  collectCoverageFrom: [
    'src/**/*.ts',
    '!src/**/*.d.ts',
    '!src/index.ts',
    // Excluir bootstrap/infra y controladores del cálculo para enfocarnos en core
    '!src/app.ts',
    '!src/routes/**',
    '!src/controllers/**',
    '!src/middleware/**',
    '!src/utils/bootstrap.util.ts',
    // Excluir archivo legacy no utilizado y servicio de métricas infra
    '!src/services/allocate-day.ts',
    '!src/services/metrics.service.ts',
  ],
  coverageDirectory: 'coverage',
  coverageReporters: ['text', 'lcov', 'html'],
};
