FROM node:24-alpine AS build
WORKDIR /source
COPY src/web/package*.json ./
RUN npm ci
COPY src/web/ .
RUN npm run build

FROM nginxinc/nginx-unprivileged:alpine
COPY deploy/docker/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /source/dist /usr/share/nginx/html
EXPOSE 8080
