FROM node:20-alpine AS build
WORKDIR /app
COPY api/package.json api/package-lock.json* api/yarn.lock* api/pnpm-lock.yaml* ./
RUN if [ -f package-lock.json ]; then npm ci;     elif [ -f yarn.lock ]; then yarn --frozen-lockfile;     elif [ -f pnpm-lock.yaml ]; then corepack enable && pnpm i --frozen-lockfile;     else npm i; fi
COPY api/tsconfig.json ./
COPY api/src ./src
RUN npm run build || (echo "fallback tsc" && npx tsc)

FROM node:20-alpine
WORKDIR /app
COPY --from=build /app/node_modules ./node_modules
COPY --from=build /app/dist ./dist
COPY api/package.json ./package.json
COPY api-specification.json ./api-specification.json
EXPOSE 3000
CMD ["node","dist/src/index.js"]
