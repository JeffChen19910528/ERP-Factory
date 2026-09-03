<script setup lang="ts">
import { onMounted, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import { taxAccountMappingsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import { TAX_DIRECTIONS, type TaxAccountMappingDto, type TaxDirection } from '../types'

/**
 * Tax Account Mapping - Finance-owned configuration mapping an existing Tax Profile + direction to an existing
 * GL Account (docs/specifications/usecases/finance/TaxPosting.md). Never a duplicate of Tax master data.
 */

const auth = useAuthStore()
const mappings = ref<TaxAccountMappingDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const newTaxProfileId = ref('')
const newDirection = ref<TaxDirection>('Input')
const newAccountId = ref('')

async function load() {
  loading.value = true
  try {
    const result = await taxAccountMappingsApi.search(1, 100)
    mappings.value = result.items
  } finally {
    loading.value = false
  }
}

async function create() {
  errorMessage.value = null
  try {
    await taxAccountMappingsApi.create({ taxProfileId: newTaxProfileId.value, direction: newDirection.value, accountId: newAccountId.value })
    newTaxProfileId.value = ''
    newAccountId.value = ''
    await load()
  } catch {
    errorMessage.value = 'Failed to create this Tax Account Mapping.'
  }
}

async function toggle(mapping: TaxAccountMappingDto) {
  if (mapping.isActive) {
    await taxAccountMappingsApi.deactivate(mapping.id)
  } else {
    await taxAccountMappingsApi.activate(mapping.id)
  }
  await load()
}

onMounted(load)
</script>

<template>
  <div class="tax-account-mappings">
    <h1>Tax Account Mappings</h1>
    <p v-if="errorMessage" class="tax-account-mappings__error">{{ errorMessage }}</p>

    <div v-if="auth.hasPermission('Finance.TaxAccountMapping.Create')" class="tax-account-mappings__form">
      <InputText v-model="newTaxProfileId" placeholder="Tax Profile Id" />
      <Select v-model="newDirection" :options="TAX_DIRECTIONS" />
      <InputText v-model="newAccountId" placeholder="GL Account Id" />
      <Button label="Add Mapping" icon="pi pi-plus" @click="create" />
    </div>

    <DataTable :value="mappings" :loading="loading" dataKey="id">
      <Column field="taxProfileId" header="Tax Profile Id" />
      <Column field="direction" header="Direction" />
      <Column field="accountId" header="Account Id" />
      <Column header="Active">
        <template #body="{ data }">
          <Tag :value="data.isActive ? 'Active' : 'Inactive'" :severity="data.isActive ? 'success' : 'secondary'" />
        </template>
      </Column>
      <Column header="Actions">
        <template #body="{ data }">
          <Button
            v-if="auth.hasPermission('Finance.TaxAccountMapping.Update')" :label="data.isActive ? 'Deactivate' : 'Activate'"
            size="small" text @click="toggle(data)"
          />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.tax-account-mappings__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.tax-account-mappings__form {
  display: flex;
  gap: 0.75rem;
  align-items: center;
  margin-bottom: 1rem;
}
</style>
