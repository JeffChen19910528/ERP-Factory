<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import Password from 'primevue/password'
import Button from 'primevue/button'
import { useAuthStore } from '../stores/auth'

const router = useRouter()
const auth = useAuthStore()
const form = reactive({ tenantId: '', userName: '', password: '' })
const loading = ref(false)
const errorMessage = ref<string | null>(null)

async function submit() {
  loading.value = true
  errorMessage.value = null
  try {
    await auth.login(form.tenantId, form.userName, form.password)
    router.push('/sales/quotations')
  } catch {
    errorMessage.value = 'Invalid credentials.'
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <div class="login">
    <h1>ERP Factory</h1>
    <div class="login__field">
      <label for="tenantId">Tenant Id</label>
      <InputText id="tenantId" v-model="form.tenantId" />
    </div>
    <div class="login__field">
      <label for="userName">Username</label>
      <InputText id="userName" v-model="form.userName" />
    </div>
    <div class="login__field">
      <label for="password">Password</label>
      <Password id="password" v-model="form.password" :feedback="false" />
    </div>
    <p v-if="errorMessage" class="login__error">{{ errorMessage }}</p>
    <Button label="Sign in" :loading="loading" @click="submit" />
  </div>
</template>

<style scoped>
.login {
  max-width: 20rem;
  margin: 4rem auto;
}
.login__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.login__error {
  color: var(--p-red-500, #e24c4c);
}
</style>
