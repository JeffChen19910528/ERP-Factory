<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import Password from 'primevue/password'
import Button from 'primevue/button'
import Select from 'primevue/select'
import { useAuthStore } from '../stores/auth'
import { t, locale, setLocale, availableLocales } from '../i18n'
import type { Locale } from '../i18n'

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
    errorMessage.value = t('login.invalidCredentials')
  } finally {
    loading.value = false
  }
}

function onLocaleChange(value: Locale) {
  setLocale(value)
}
</script>

<template>
  <div class="login">
    <Select
      class="login__locale"
      :modelValue="locale"
      :options="availableLocales"
      optionLabel="label"
      optionValue="code"
      :aria-label="t('common.language')"
      @update:modelValue="onLocaleChange"
    />
    <h1>{{ t('login.title') }}</h1>
    <div class="login__field">
      <label for="tenantId">{{ t('login.tenantId') }}</label>
      <InputText id="tenantId" v-model="form.tenantId" />
    </div>
    <div class="login__field">
      <label for="userName">{{ t('login.username') }}</label>
      <InputText id="userName" v-model="form.userName" />
    </div>
    <div class="login__field">
      <label for="password">{{ t('login.password') }}</label>
      <Password id="password" v-model="form.password" :feedback="false" />
    </div>
    <p v-if="errorMessage" class="login__error">{{ errorMessage }}</p>
    <Button :label="t('login.signIn')" :loading="loading" @click="submit" />
  </div>
</template>

<style scoped>
.login {
  max-width: 20rem;
  margin: 4rem auto;
}
.login__locale {
  width: 9rem;
  margin-bottom: 1rem;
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
