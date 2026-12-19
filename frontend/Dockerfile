# syntax=docker/dockerfile:1

FROM node:20-alpine AS build
WORKDIR /app

ARG API_URL=/api/

COPY package.json package-lock.json ./
RUN npm ci

COPY . .

# Point the built bundle to the configured API_URL (default: same-origin /api/ proxied by Nginx)
RUN sed -i "s|apiUrl:.*|apiUrl: '${API_URL}',|" src/environments/environments.ts \
    && npm run build

FROM nginx:1.27-alpine AS runtime

COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/frontend /usr/share/nginx/html

EXPOSE 80

CMD ["nginx", "-g", "daemon off;"]
