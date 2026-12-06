<script setup>
import DefaultTheme from 'vitepress/theme'
import lightScreenshot from '../../images/instances-light.png'
import darkScreenshot from '../../images/instances-dark.png'
</script>

<template>
  <DefaultTheme.Layout>
    <template #home-hero-image>
      <a class="launcher-screen light-only" :href="lightScreenshot" aria-label="查看浅色主题实例页原图">
        <img :src="lightScreenshot" width="1220" height="740" alt="LauncherGo 实例页，显示三个服务器的运行状态、端口和操作">
      </a>
      <a class="launcher-screen dark-only" :href="darkScreenshot" aria-label="查看深色主题实例页原图">
        <img :src="darkScreenshot" width="1220" height="740" alt="LauncherGo 深色实例页，显示三个服务器的运行状态、端口和操作">
      </a>
    </template>
  </DefaultTheme.Layout>
</template>
