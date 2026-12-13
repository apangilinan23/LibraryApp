const { env } = require('process');

const target = env.LIBRARY_API_URL || (env.ASPNETCORE_HTTPS_PORT ? `https://localhost:${env.ASPNETCORE_HTTPS_PORT}` :
  env.ASPNETCORE_URLS ? env.ASPNETCORE_URLS.split(';')[0] : 'https://localhost:7294');

const PROXY_CONFIG = [
  {
    context: [
      "/api/**",
    ],
    target,
    secure: false
  }
]

module.exports = PROXY_CONFIG;
