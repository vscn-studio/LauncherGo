<script setup>
import { data as versions } from './index.data.mjs'
</script>

# 版本记录

在 [GitHub Releases](https://github.com/vscn-studio/LauncherGo/releases) 下载对应版本的安装包。带有 `pre` 的版本为预发行版。

<table>
  <thead>
    <tr><th scope="col">版本</th><th scope="col">更新说明</th></tr>
  </thead>
  <tbody>
    <tr v-for="version in versions" :key="version">
      <th scope="row">{{ version }}</th>
      <td>
        <a :href="`./${version}.zh-CN.html`" :aria-label="`${version} 中文更新说明`">简体中文</a>
        · <a :href="`./${version}.en-US.html`" :aria-label="`${version} release notes in English`" lang="en">English</a>
      </td>
    </tr>
  </tbody>
</table>
