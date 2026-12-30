import type { Plugin } from 'vite'

const publicPaths = {
  '/index.html': '/',
  '/how-to-play/index.html': '/how-to-play/',
} as const

export function publicSeo(publicOrigin: string): Plugin {
  const origin = new URL(publicOrigin)
  if (!['https:', 'http:'].includes(origin.protocol) || origin.href !== origin.origin + '/') {
    throw new Error('JOELITAIRE_PUBLIC_ORIGIN must be an HTTP(S) origin without a path, query, or fragment.')
  }

  const pageUrls = Object.values(publicPaths).map(path => origin.origin + path)
  const sitemap = [
    '<?xml version="1.0" encoding="UTF-8"?>',
    '<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">',
    ...pageUrls.map(url => `  <url><loc>${url}</loc></url>`),
    '</urlset>',
    '',
  ].join('\n')
  const robots = `User-agent: *\nSitemap: ${origin.origin}/sitemap.xml\n`

  return {
    name: 'joelitaire-public-seo',
    transformIndexHtml(_html, { path }) {
      const documentPath = path.endsWith('/') ? path + 'index.html' : path
      const page = publicPaths[documentPath as keyof typeof publicPaths]
      if (!page) return
      const url = origin.origin + page
      return [
        { tag: 'link', attrs: { rel: 'canonical', href: url }, injectTo: 'head' },
        { tag: 'meta', attrs: { property: 'og:url', content: url }, injectTo: 'head' },
      ]
    },
    generateBundle() {
      this.emitFile({ type: 'asset', fileName: 'sitemap.xml', source: sitemap })
      this.emitFile({ type: 'asset', fileName: 'robots.txt', source: robots })
    },
    configureServer(server) {
      server.middlewares.use((request, response, next) => {
        const path = request.url?.split('?')[0]
        if (path === '/sitemap.xml') {
          response.setHeader('Content-Type', 'application/xml; charset=utf-8')
          response.end(sitemap)
        } else if (path === '/robots.txt') {
          response.setHeader('Content-Type', 'text/plain; charset=utf-8')
          response.end(robots)
        } else {
          next()
        }
      })
    },
  }
}
