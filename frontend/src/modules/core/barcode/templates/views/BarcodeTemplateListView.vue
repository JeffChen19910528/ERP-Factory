<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Select from 'primevue/select'
import { useAuthStore } from '../../../../../stores/auth'
import { barcodeTemplatesApi } from '../api'
import { BARCODE_SYMBOLOGIES, GS1_APPLICATION_IDENTIFIERS, type BarcodeSymbology, type BarcodeTemplateDto, type Gs1ElementInput } from '../types'

const auth = useAuthStore()
const templates = ref<BarcodeTemplateDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const showCreateDialog = ref(false)
const saving = ref(false)

const form = reactive({
  name: '',
  symbology: 'Ean13' as BarcodeSymbology,
  formatPattern: '',
  remark: ''
})
const gs1Elements = ref<Gs1ElementInput[]>([])

function resetForm() {
  form.name = ''
  form.symbology = 'Ean13'
  form.formatPattern = ''
  form.remark = ''
  gs1Elements.value = []
}

function addGs1Element() {
  gs1Elements.value.push({ applicationIdentifier: '01', fieldName: '', order: gs1Elements.value.length })
}

function removeGs1Element(index: number) {
  gs1Elements.value.splice(index, 1)
}

async function load() {
  loading.value = true
  try {
    const result = await barcodeTemplatesApi.search()
    templates.value = result.items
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
    await barcodeTemplatesApi.create({
      name: form.name,
      symbology: form.symbology,
      formatPattern: form.symbology === 'Gs1' ? null : form.formatPattern || null,
      gs1Elements: form.symbology === 'Gs1' ? gs1Elements.value : [],
      remark: form.remark || null
    })
    showCreateDialog.value = false
    await load()
  } catch {
    errorMessage.value = 'Failed to create Barcode Template. Non-GS1 symbologies require a FormatPattern; GS1 requires at least one supported Application Identifier element.'
  } finally {
    saving.value = false
  }
}

async function withAction(action: () => Promise<void>) {
  try {
    await action()
    await load()
  } catch {
    errorMessage.value = 'Action failed - the Template may have changed since it was loaded.'
  }
}

const activate = (id: string) => withAction(() => barcodeTemplatesApi.activate(id))
const deactivate = (id: string) => withAction(() => barcodeTemplatesApi.deactivate(id))

async function remove(id: string) {
  if (!confirm('Delete this Barcode Template? Templates still referenced by a Barcode Definition cannot be deleted.')) {
    return
  }
  await withAction(() => barcodeTemplatesApi.remove(id))
}

onMounted(load)
</script>

<template>
  <div class="barcode-template-list">
    <div class="barcode-template-list__header">
      <h1>Barcode Templates</h1>
      <Button
        v-if="auth.hasPermission('Barcode.Template.Create')"
        label="New Template"
        icon="pi pi-plus"
        @click="openCreateDialog"
      />
    </div>

    <p class="barcode-template-list__hint">
      A reusable barcode layout for one Symbology. Barcode is a Platform capability - it never owns
      business data; any module can generate/parse barcodes for its own entities through this Template.
    </p>

    <p v-if="errorMessage" class="barcode-template-list__error">{{ errorMessage }}</p>

    <DataTable :value="templates" :loading="loading" dataKey="id">
      <Column field="name" header="Name" />
      <Column field="symbology" header="Symbology" />
      <Column field="formatPattern" header="Format Pattern">
        <template #body="{ data }">{{ data.formatPattern ?? '-' }}</template>
      </Column>
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="data.status === 'Active' ? 'success' : 'secondary'" />
        </template>
      </Column>
      <Column header="Actions" v-if="auth.hasPermission('Barcode.Template.ChangeStatus') || auth.hasPermission('Barcode.Template.Delete')">
        <template #body="{ data }">
          <div class="barcode-template-list__actions">
            <Button
              v-if="auth.hasPermission('Barcode.Template.ChangeStatus') && data.status !== 'Active'"
              label="Activate" size="small" text @click="activate(data.id)"
            />
            <Button
              v-if="auth.hasPermission('Barcode.Template.ChangeStatus') && data.status !== 'Inactive'"
              label="Deactivate" size="small" text severity="secondary" @click="deactivate(data.id)"
            />
            <Button
              v-if="auth.hasPermission('Barcode.Template.Delete')"
              icon="pi pi-trash" size="small" text severity="danger" @click="remove(data.id)"
            />
          </div>
        </template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showCreateDialog" header="New Barcode Template" modal :style="{ width: '34rem' }">
      <div class="barcode-template-list__field">
        <label for="name">Name</label>
        <InputText id="name" v-model="form.name" />
      </div>
      <div class="barcode-template-list__field">
        <label for="symbology">Symbology</label>
        <Select id="symbology" v-model="form.symbology" :options="BARCODE_SYMBOLOGIES" />
      </div>

      <div v-if="form.symbology !== 'Gs1'" class="barcode-template-list__field">
        <label for="formatPattern">Format Pattern</label>
        <InputText id="formatPattern" v-model="form.formatPattern" placeholder="e.g. {ProductCode}" />
      </div>

      <div v-else>
        <h3>GS1 Elements</h3>
        <div v-for="(element, index) in gs1Elements" :key="index" class="barcode-template-list__gs1-row">
          <Select v-model="element.applicationIdentifier" :options="GS1_APPLICATION_IDENTIFIERS" />
          <InputText v-model="element.fieldName" placeholder="Field Name (e.g. GTIN)" />
          <InputNumber v-model="element.order" placeholder="Order" />
          <Button icon="pi pi-trash" severity="danger" text @click="removeGs1Element(index)" />
        </div>
        <Button label="Add Element" icon="pi pi-plus" text @click="addGs1Element" />
      </div>

      <div class="barcode-template-list__field">
        <label for="remark">Remark</label>
        <InputText id="remark" v-model="form.remark" />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showCreateDialog = false" />
        <Button label="Save" :loading="saving" @click="save" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.barcode-template-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.barcode-template-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.barcode-template-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.barcode-template-list__actions {
  display: flex;
  gap: 0.25rem;
}
.barcode-template-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.barcode-template-list__gs1-row {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  margin-bottom: 0.5rem;
}
</style>
