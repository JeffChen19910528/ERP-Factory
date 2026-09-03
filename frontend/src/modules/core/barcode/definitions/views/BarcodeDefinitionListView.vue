<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import Checkbox from 'primevue/checkbox'
import { useAuthStore } from '../../../../../stores/auth'
import { barcodeDefinitionsApi } from '../api'
import type { BarcodeDefinitionDto, CreateBarcodeDefinitionRequest } from '../types'

const auth = useAuthStore()
const definitions = ref<BarcodeDefinitionDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const showCreateDialog = ref(false)
const saving = ref(false)

const form = reactive<CreateBarcodeDefinitionRequest>({
  entityType: '',
  barcodeTemplateId: '',
  isDefault: false
})

function resetForm() {
  form.entityType = ''
  form.barcodeTemplateId = ''
  form.isDefault = false
}

async function load() {
  loading.value = true
  try {
    const result = await barcodeDefinitionsApi.search()
    definitions.value = result.items
  } finally {
    loading.value = false
  }
}

function openCreateDialog() {
  resetForm()
  errorMessage.value = null
  showCreateDialog.value = true
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    await barcodeDefinitionsApi.create({ ...form })
    showCreateDialog.value = false
    await load()
  } catch {
    errorMessage.value = 'Failed to create Barcode Definition. The Template must exist, and only one Default may exist per EntityType (clear the existing Default first).'
  } finally {
    saving.value = false
  }
}

async function withAction(action: () => Promise<void>) {
  try {
    await action()
    await load()
  } catch {
    errorMessage.value = 'Action failed - the Definition may have changed since it was loaded.'
  }
}

const setDefault = (id: string) => withAction(() => barcodeDefinitionsApi.setDefault(id))
const clearDefault = (id: string) => withAction(() => barcodeDefinitionsApi.clearDefault(id))
const remove = (id: string) => withAction(() => barcodeDefinitionsApi.remove(id))

onMounted(load)
</script>

<template>
  <div class="barcode-definition-list">
    <div class="barcode-definition-list__header">
      <h1>Barcode Definitions</h1>
      <Button
        v-if="auth.hasPermission('Barcode.Definition.Create')"
        label="New Definition"
        icon="pi pi-plus"
        @click="openCreateDialog"
      />
    </div>

    <p class="barcode-definition-list__hint">
      Maps a business EntityType (e.g. "MasterData.Product") to the Barcode Template it uses by default.
      Barcode never validates EntityType against any other module - it is accepted purely as context.
    </p>

    <p v-if="errorMessage" class="barcode-definition-list__error">{{ errorMessage }}</p>

    <DataTable :value="definitions" :loading="loading" dataKey="id">
      <Column field="entityType" header="Entity Type" />
      <Column field="barcodeTemplateId" header="Template Id" />
      <Column header="Default">
        <template #body="{ data }">
          <Tag :value="data.isDefault ? 'Yes' : 'No'" :severity="data.isDefault ? 'success' : 'secondary'" />
        </template>
      </Column>
      <Column header="Actions" v-if="auth.hasPermission('Barcode.Definition.Update') || auth.hasPermission('Barcode.Definition.Delete')">
        <template #body="{ data }">
          <div class="barcode-definition-list__actions">
            <Button v-if="auth.hasPermission('Barcode.Definition.Update') && !data.isDefault" label="Set Default" size="small" text @click="setDefault(data.id)" />
            <Button v-if="auth.hasPermission('Barcode.Definition.Update') && data.isDefault" label="Clear Default" size="small" text severity="secondary" @click="clearDefault(data.id)" />
            <Button v-if="auth.hasPermission('Barcode.Definition.Delete')" icon="pi pi-trash" size="small" text severity="danger" @click="remove(data.id)" />
          </div>
        </template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showCreateDialog" header="New Barcode Definition" modal :style="{ width: '28rem' }">
      <div class="barcode-definition-list__field">
        <label for="entityType">Entity Type</label>
        <InputText id="entityType" v-model="form.entityType" placeholder="e.g. MasterData.Product" />
      </div>
      <div class="barcode-definition-list__field">
        <label for="barcodeTemplateId">Barcode Template Id</label>
        <InputText id="barcodeTemplateId" v-model="form.barcodeTemplateId" />
      </div>
      <div class="barcode-definition-list__field barcode-definition-list__checkbox">
        <Checkbox v-model="form.isDefault" binary inputId="isDefault" />
        <label for="isDefault">Set as Default for this Entity Type</label>
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showCreateDialog = false" />
        <Button label="Save" :loading="saving" @click="save" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.barcode-definition-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.barcode-definition-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.barcode-definition-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.barcode-definition-list__actions {
  display: flex;
  gap: 0.25rem;
}
.barcode-definition-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.barcode-definition-list__checkbox {
  flex-direction: row;
  align-items: center;
  gap: 0.5rem;
}
</style>
