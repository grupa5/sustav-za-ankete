# syntax=docker/dockerfile:1

# ---------- Build ----------
FROM --platform=$BUILDPLATFORM node:24-alpine AS build
WORKDIR /app

# Prvo samo package datoteke -> npm ci se kešira dok se ne promijene paketi.
COPY package.json package-lock.json ./
RUN npm ci

# Zatim ostatak koda.
COPY . .

# Vite ugrađuje VITE_* varijable u JavaScript u trenutku builda,
# zato se adresa API-ja predaje kao build argument (iz .env preko compose.yaml).
ARG VITE_API_URL
ENV VITE_API_URL=$VITE_API_URL

RUN npm run build

# ---------- Runtime ----------
FROM nginx:1.29-alpine AS runtime

COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html

EXPOSE 80
