# syntax=docker/dockerfile:1
# The web image of the deployment (I21, spec 15 §2, ADR-0016): the production build of src/web (Vite) served by
# nginx, non-root on port 8080. /api is proxied to API_URL with buffering off, so the image works alone too; in the
# compose stack the edge proxy (Caddy) sends /api straight to the API.
#   docker build -f deploy/docker/web.Dockerfile -t docsearch-web:local .
# The build context is the repository root.

FROM node:24.22.3-alpine AS build
WORKDIR /web
COPY src/web/package.json src/web/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY src/web/ ./
RUN npm run build

# The unprivileged variant runs as the user nginx (uid 101) on port 8080. Its tags name the minor version only.
FROM nginxinc/nginx-unprivileged:1.31-alpine
# Every image of the project carries this label: docker images --filter label=project=docsearch finds them.
LABEL project=docsearch
# The entrypoint writes /etc/nginx/conf.d/default.conf from the template with the environment (envsubst);
# NGINX_ENTRYPOINT_LOCAL_RESOLVERS puts the container's DNS server into NGINX_LOCAL_RESOLVERS, so the API's address is
# looked up again when its container is replaced.
COPY deploy/docker/web.nginx.conf.template /etc/nginx/templates/default.conf.template
COPY --from=build /web/dist /usr/share/nginx/html
ENV API_URL=http://api:8080 \
    NGINX_ENTRYPOINT_LOCAL_RESOLVERS=1
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=3s --start-period=10s --start-interval=1s --retries=3 \
    CMD wget -q --spider http://127.0.0.1:8080/ || exit 1
