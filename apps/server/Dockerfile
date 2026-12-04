FROM node:22-bookworm-slim
WORKDIR /app
RUN corepack enable
COPY package.json pnpm-workspace.yaml pnpm-lock.yaml ./
COPY apps/server/package.json apps/server/package.json
COPY apps/client/package.json apps/client/package.json
COPY packages/shared/package.json packages/shared/package.json
RUN pnpm install --frozen-lockfile
COPY . .
ENV HOST=0.0.0.0 PORT=8787
EXPOSE 8787
VOLUME ["/app/apps/server/data"]
CMD ["pnpm", "--filter", "@neuralis/server", "start"]
