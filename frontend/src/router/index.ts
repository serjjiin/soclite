import { createRouter, createWebHistory } from 'vue-router'
import HomeView from '../views/HomeView.vue'

const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/', name: 'home', component: HomeView },
    {
      path: '/assets',
      name: 'assets',
      component: () => import('../views/AssetsView.vue')
    }
  ]
})

export default router
