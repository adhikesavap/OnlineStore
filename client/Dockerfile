FROM node:24-alpine AS build
WORKDIR /src

# The packages only change when these two files do, so Docker can reuse this step.
COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npm run build

FROM nginx:1.29-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /src/dist/online-store/browser /usr/share/nginx/html
