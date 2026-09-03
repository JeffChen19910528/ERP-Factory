<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Textarea from 'primevue/textarea'
import Button from 'primevue/button'
import { dashboardDefinitionsApi } from '../api'

const router = useRouter()

const code = ref('')
const name = ref('')
const category = ref('Platform')
const description = ref('')
const requiredPermission = ref('')
const columnCount = ref(12)
const submitting = ref(false)
const error = ref<string | null>(null)

async function submit() {
  error.value = null
  submitting.value = true
  try {
    const id = await dashboardDefinitionsApi.create({
      code: code.value,
      name: name.value,
      category: category.value,
      description: description.value || null,
      columnCount: columnCount.value,
      rowHeightPx: null,
      gapPx: null,
      requiredPermission: requiredPermission.value || null
    })

    router.push(`/core/dashboards/${id}`)
  } catch (e) {
    error.value = e instanceof Error ? e.message : 'Failed to create dashboard.'
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <div class="dashboard-definition-create">
    <h1>New Dashboard</h1>

    <div class="field">
      <label>Code</label>
      <InputText v-model="code" />
    </div>
    <div class="field">
      <label>Name</label>
      <InputText v-model="name" />
    </div>
    <div class="field">
      <label>Category</label>
      <InputText v-model="category" />
    </div>
    <div class="field">
      <label>Description</label>
      <Textarea v-model="description" rows="2" />
    </div>
    <div class="field">
      <label>Grid Columns</label>
      <InputNumber v-model="columnCount" :min="1" />
    </div>
    <div class="field">
      <label>Required Permission (optional - gates who can render this dashboard's data, beyond who can view its definition)</label>
      <InputText v-model="requiredPermission" placeholder="e.g. Finance.Read" />
    </div>

    <p v-if="error" class="error">{{ error }}</p>

    <Button label="Create" :loading="submitting" @click="submit" />
  </div>
</template>

<style scoped>
.field {
  margin-bottom: 1rem;
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  max-width: 640px;
}
.error {
  color: var(--p-red-500, #dc2626);
}
</style>
