<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Select from 'primevue/select'
import Textarea from 'primevue/textarea'
import { wavesApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import { WAVE_PRIORITIES, type WaveDto, type WavePriority } from '../types'

const router = useRouter()
const auth = useAuthStore()
const waves = ref<WaveDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const showManualCreateDialog = ref(false)
const showGenerateDialog = ref(false)
const saving = ref(false)

interface ManualCreateFormState {
  warehouseId: string
  pickListIds: string
  priority: WavePriority
  remark: string
}

const manualForm = reactive<ManualCreateFormState>({
  warehouseId: '',
  pickListIds: '',
  priority: 'Medium',
  remark: ''
})

interface GenerateFormState {
  warehouseId: string
  maxPickLists: number | null
  priority: WavePriority
  remark: string
}

const generateForm = reactive<GenerateFormState>({
  warehouseId: '',
  maxPickLists: null,
  priority: 'Medium',
  remark: ''
})

function resetManualForm() {
  manualForm.warehouseId = ''
  manualForm.pickListIds = ''
  manualForm.priority = 'Medium'
  manualForm.remark = ''
}

function resetGenerateForm() {
  generateForm.warehouseId = ''
  generateForm.maxPickLists = null
  generateForm.priority = 'Medium'
  generateForm.remark = ''
}

async function load() {
  loading.value = true
  try {
    const result = await wavesApi.search()
    waves.value = result.items
  } finally {
    loading.value = false
  }
}

function openManualCreateDialog() {
  resetManualForm()
  errorMessage.value = null
  showManualCreateDialog.value = true
}

function openGenerateDialog() {
  resetGenerateForm()
  errorMessage.value = null
  showGenerateDialog.value = true
}

async function saveManual() {
  saving.value = true
  errorMessage.value = null
  try {
    const pickListIds = manualForm.pickListIds
      .split(/[\s,]+/)
      .map((value) => value.trim())
      .filter((value) => value.length > 0)
    await wavesApi.create({
      warehouseId: manualForm.warehouseId,
      pickListIds,
      priority: manualForm.priority,
      remark: manualForm.remark || null
    })
    showManualCreateDialog.value = false
    await load()
  } catch (error) {
    errorMessage.value =
      'Failed to create Wave. Every Pick List must exist, belong to this Company and Warehouse, and have Status = Pending, and not already belong to another active Wave.'
  } finally {
    saving.value = false
  }
}

async function saveGenerate() {
  saving.value = true
  errorMessage.value = null
  try {
    await wavesApi.generate({
      warehouseId: generateForm.warehouseId,
      maxPickLists: generateForm.maxPickLists ?? 0,
      priority: generateForm.priority,
      remark: generateForm.remark || null
    })
    showGenerateDialog.value = false
    await load()
  } catch (error) {
    errorMessage.value = 'Failed to generate Wave. There may be no eligible Pending Pick Lists in this Warehouse.'
  } finally {
    saving.value = false
  }
}

function statusSeverity(status: string): 'success' | 'warn' | 'danger' | 'secondary' | 'info' {
  switch (status) {
    case 'Completed':
      return 'success'
    case 'Cancelled':
      return 'danger'
    case 'Released':
      return 'info'
    default:
      return 'secondary'
  }
}

onMounted(load)
</script>

<template>
  <div class="wave-list">
    <div class="wave-list__header">
      <h1>Waves</h1>
      <div class="wave-list__header-actions">
        <Button
          v-if="auth.hasPermission('WarehouseManagement.Wave.Create')"
          label="New Wave"
          icon="pi pi-plus"
          @click="openManualCreateDialog"
        />
        <Button
          v-if="auth.hasPermission('WarehouseManagement.Wave.Generate')"
          label="Generate Wave"
          icon="pi pi-bolt"
          severity="secondary"
          @click="openGenerateDialog"
        />
      </div>
    </div>

    <p class="wave-list__hint">
      A Wave batches multiple already-existing, Pending Pick Lists in one Warehouse into one coordinated
      release - grouping, prioritizing, and releasing picking work together. Wave Picking never touches a
      Pick List Line and never calls Inventory; execution remains entirely Picking's own responsibility.
    </p>

    <p v-if="errorMessage" class="wave-list__error">{{ errorMessage }}</p>

    <DataTable :value="waves" :loading="loading" dataKey="id" @row-click="(e) => router.push(`/warehouse-management/waves/${e.data.id}`)">
      <Column field="warehouseId" header="Warehouse" />
      <Column field="priority" header="Priority" />
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="statusSeverity(data.status)" />
        </template>
      </Column>
      <Column header="Pick Lists">
        <template #body="{ data }">{{ data.lines?.length ?? 0 }}</template>
      </Column>
      <Column field="remark" header="Remark">
        <template #body="{ data }">{{ data.remark ?? '-' }}</template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showManualCreateDialog" header="New Wave" modal :style="{ width: '34rem' }">
      <div class="wave-list__field">
        <label for="manualWarehouseId">Warehouse Id</label>
        <InputText id="manualWarehouseId" v-model="manualForm.warehouseId" />
      </div>
      <div class="wave-list__field">
        <label for="pickListIds">Pick List Ids (comma or newline separated)</label>
        <Textarea id="pickListIds" v-model="manualForm.pickListIds" rows="4" />
      </div>
      <div class="wave-list__field">
        <label for="manualPriority">Priority</label>
        <Select id="manualPriority" v-model="manualForm.priority" :options="WAVE_PRIORITIES" />
      </div>
      <div class="wave-list__field">
        <label for="manualRemark">Remark</label>
        <InputText id="manualRemark" v-model="manualForm.remark" />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showManualCreateDialog = false" />
        <Button label="Save" :loading="saving" @click="saveManual" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showGenerateDialog" header="Generate Wave" modal :style="{ width: '34rem' }">
      <p class="wave-list__hint">
        Automatic Wave Generation selects eligible Pending Pick Lists in the given Warehouse itself -
        oldest-created first, capped at Max Pick Lists - no need to list them manually.
      </p>
      <div class="wave-list__field">
        <label for="generateWarehouseId">Warehouse Id</label>
        <InputText id="generateWarehouseId" v-model="generateForm.warehouseId" />
      </div>
      <div class="wave-list__field">
        <label for="maxPickLists">Max Pick Lists</label>
        <InputNumber id="maxPickLists" v-model="generateForm.maxPickLists" :min="1" />
      </div>
      <div class="wave-list__field">
        <label for="generatePriority">Priority</label>
        <Select id="generatePriority" v-model="generateForm.priority" :options="WAVE_PRIORITIES" />
      </div>
      <div class="wave-list__field">
        <label for="generateRemark">Remark</label>
        <InputText id="generateRemark" v-model="generateForm.remark" />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showGenerateDialog = false" />
        <Button label="Generate" :loading="saving" @click="saveGenerate" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.wave-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.wave-list__header-actions {
  display: flex;
  gap: 0.5rem;
}
.wave-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.wave-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.wave-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.wave-list__row {
  display: flex;
  gap: 0.75rem;
}
.wave-list__row .wave-list__field {
  flex: 1;
}
</style>
