# syntax=docker/dockerfile:1

FROM node:20-alpine AS build
WORKDIR /app

# package-lock.json is committed (see .gitignore) specifically so this layer is reproducible.
COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npm run build -- --configuration production

FROM nginxinc/nginx-unprivileged:1.27-alpine AS runtime

# nginx-unprivileged (vs. the standard nginx image) runs entirely as a non-root user and
# binds to port 8080 out of the box, instead of the master process starting as root to
# claim privileged port 80.
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/frontend/browser /usr/share/nginx/html

EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=10s --retries=3 \
    CMD wget -qO- http://127.0.0.1:8080/ || exit 1
