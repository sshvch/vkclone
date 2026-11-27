FROM node:22-alpine AS build
WORKDIR /app

COPY package.json package-lock.json ./
RUN npm ci

COPY . .

ARG VITE_API_URL=http://localhost:5143/api
ARG VITE_USERS_API_URL=http://localhost:5260/api
ARG VITE_CHAT_API_URL=http://localhost:5281/api
ARG VITE_CHAT_HUB_URL=http://localhost:5281/hubs/chat
ARG VITE_CONTENT_API_URL=http://localhost:5119/api

ENV VITE_API_URL=$VITE_API_URL \
    VITE_USERS_API_URL=$VITE_USERS_API_URL \
    VITE_CHAT_API_URL=$VITE_CHAT_API_URL \
    VITE_CHAT_HUB_URL=$VITE_CHAT_HUB_URL \
    VITE_CONTENT_API_URL=$VITE_CONTENT_API_URL

RUN npm run build

FROM nginx:1.27-alpine AS runtime
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html

EXPOSE 80

HEALTHCHECK --interval=30s --timeout=5s --start-period=10s --retries=3 \
    CMD wget -q --spider http://localhost/ || exit 1
