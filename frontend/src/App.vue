<script setup lang="ts">
import { RouterLink, RouterView } from 'vue-router'
</script>

<template>
  <header class="topbar">
    <div class="topbar__inner">
      <RouterLink class="brand" to="/">
        <span class="brand__mark">◣</span>
        SOC&nbsp;Lite
        <span class="brand__sub">Security Operations</span>
      </RouterLink>
      <nav class="topnav">
        <RouterLink to="/dashboard">Dashboard</RouterLink>
        <RouterLink to="/alerts">Alertas</RouterLink>
        <RouterLink to="/assets">Ativos</RouterLink>
      </nav>
    </div>
  </header>

  <main class="app-main">
    <RouterView />
  </main>
</template>
