<script setup lang="ts">
import { nextTick, ref, watch } from 'vue'
import { RouterLink, RouterView, useRoute } from 'vue-router'

// Em telas estreitas o menu rola na horizontal (main.css); mantém o link da página
// atual visível depois de cada navegação.
const route = useRoute()
const nav = ref<HTMLElement | null>(null)

watch(
  () => route.path,
  async () => {
    await nextTick()
    nav.value
      ?.querySelector<HTMLElement>('a.router-link-active')
      ?.scrollIntoView({ inline: 'nearest', block: 'nearest' })
  },
  { immediate: true }
)
</script>

<template>
  <header class="topbar">
    <div class="topbar__inner">
      <RouterLink class="brand" to="/">
        <span class="brand__mark">◣</span>
        SOC&nbsp;Lite
        <span class="brand__sub">Security Operations</span>
      </RouterLink>
      <nav ref="nav" class="topnav">
        <RouterLink to="/dashboard">Dashboard</RouterLink>
        <RouterLink to="/alerts">Alertas</RouterLink>
        <RouterLink to="/assets">Ativos</RouterLink>
        <RouterLink to="/rules">Regras</RouterLink>
      </nav>
    </div>
  </header>

  <main class="app-main">
    <RouterView />
  </main>
</template>
