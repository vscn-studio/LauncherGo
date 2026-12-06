import { statSync } from 'node:fs'
import { pathToFileURL } from 'node:url'
import { defineConfig } from 'vitepress'

const repository = 'https://github.com/vscn-studio/LauncherGo'
const base = process.env.PAGES_BASE_PATH ?? '/'
const docsRoot = new URL('../', import.meta.url).href

export default defineConfig({
  base,
  lang: 'zh-CN',
  title: 'LauncherGo',
  description: 'Vintage Story 服务器启动器项目主页、使用指南与版本记录。',
  head: [['link', { rel: 'icon', href: `${base}launchergo.svg`, type: 'image/svg+xml' }]],
  srcExclude: ['releases/README.md'],
  markdown: {
    config(md) {
      // Keep repository-relative links usable in both GitHub Markdown and the published site.
      const renderLink = md.renderer.rules.link_open
      md.renderer.rules.link_open = (tokens, index, options, env, renderer) => {
        const token = tokens[index]
        const href = token.attrGet('href')
        if (href?.startsWith('../')) {
          const target = new URL(href, pathToFileURL(env.path))
          if (!target.href.startsWith(docsRoot)) {
            const view = statSync(target).isDirectory() ? 'tree' : 'blob'
            const source = `${repository}/${view}/HEAD/docs/${env.relativePath}`
            token.attrSet('href', new URL(href, source).href)
          }
        }
        return renderLink(tokens, index, options, env, renderer)
      }
    }
  },
  themeConfig: {
    logo: '/launchergo.svg',
    nav: [
      { text: '使用文档', link: '/getting-started' },
      { text: '版本记录', link: '/releases/' }
    ],
    sidebar: [
      {
        text: '安装与入门',
        items: [
          { text: '首次开服', link: '/getting-started' },
          { text: 'Windows 安装与打包', link: '/windows-packaging' },
          { text: 'Linux 桌面版', link: '/linux-packaging' },
          { text: 'Linux CLI 与 systemd', link: '/linux-cli' }
        ]
      },
      {
        text: '服务器管理',
        items: [
          { text: 'Stratum 服务端', link: '/stratum' },
          { text: '存档编辑器', link: '/save-editor' },
          { text: 'ServerAuth 认证', link: '/serverauth-oauth2' }
        ]
      },
      {
        text: '开发与维护',
        items: [
          { text: '扩展开发', link: '/extensions' },
          { text: 'Extension development (English)', link: '/extensions.en-US' },
          { text: '运行时缓存维护（英文）', link: '/runtime-cache-maintenance' },
          { text: '版本记录', link: '/releases/' }
        ]
      }
    ],
    socialLinks: [{ icon: 'github', link: repository }],
    search: {
      provider: 'local',
      options: {
        translations: {
          button: { buttonText: '搜索文档', buttonAriaLabel: '搜索文档' },
          modal: {
            noResultsText: '没有找到相关文档',
            resetButtonTitle: '清除搜索',
            footer: { selectText: '选择', navigateText: '切换', closeText: '关闭' }
          }
        }
      }
    },
    outline: { label: '本页目录' },
    docFooter: { prev: '上一篇', next: '下一篇' },
    sidebarMenuLabel: '文档导航',
    returnToTopLabel: '返回顶部',
    darkModeSwitchLabel: '外观',
    footer: { message: '由微尘工作室（VSCN）开发与维护' }
  }
})
