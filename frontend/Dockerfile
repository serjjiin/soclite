# Frontend SOC Lite em modo desenvolvimento (Vite dev server).
# Adequado para MVP/demonstração local. Build de produção fica para o roadmap.
FROM node:20-alpine
WORKDIR /app

COPY package.json package-lock.json* ./
RUN npm install

COPY . ./

EXPOSE 5173
CMD ["npm", "run", "dev", "--", "--host", "0.0.0.0"]
