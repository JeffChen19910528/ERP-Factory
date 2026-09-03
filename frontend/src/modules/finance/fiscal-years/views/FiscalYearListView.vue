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
import DatePicker from 'primevue/datepicker'
import { fiscalYearsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { FiscalYearDto } from '../types'

const auth = useAuthStore()
const router = useRouter()

const fiscalYears = ref<FiscalYearDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)
const busy = ref(false)

const showCreateDialog = ref(false)
const saving = ref(false)

function todayIso(): string {
  return new Date().toISOString().slice(0, 10)
}

function toIsoDate(date: Date | null): string | null {
  return date ? date.toISOString().slice(0, 10) : null
}

const createForm = reactive({
  code: '',
  startDateInput: new Date(),
  endDateInput: (() => {
    const d = new Date()
    d.setFullYear(d.getFullYear() + 1)
    d.setDate(d.getDate() - 1)
    return d
  })(),
  periodCount: 12
})

function resetCreateForm() {
  createForm.code = ''
  createForm.startDateInput = new Date()
  const end = new Date()
  end.setFullYear(end.getFullYear() + 1)
  end.setDate(end.getDate() - 1)
  createForm.endDateInput = end
  createForm.periodCount = 12
}

async function load() {
  loading.value = true
  try {
    const result = await fiscalYearsApi.search(1, 100)
    fiscalYears.value = result.items
  } finally {
    loading.value = false
  }
}

function openCreateDialog() {
  resetCreateForm()
  errorMessage.value = null
  showCreateDialog.value = true
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    await fiscalYearsApi.open({
      code: createForm.code,
      startDate: toIsoDate(createForm.startDateInput) ?? todayIso(),
      endDate: toIsoDate(createForm.endDateInput) ?? todayIso(),
      periodCount: createForm.periodCount
    })
    showCreateDialog.value = false
    await load()
  } catch {
    errorMessage.value =
      'Failed to open Fiscal Year. The date range must not overlap another Fiscal Year in the same Company.'
  } finally {
    saving.value = false
  }
}

async function prepareClosing(fiscalYear: FiscalYearDto) {
  if (!confirm(`Prepare Closing for Fiscal Year ${fiscalYear.code}? This validates every Period is Closed and no Draft Journal Entries remain.`)) {
    return
  }
  busy.value = true
  errorMessage.value = null
  try {
    await fiscalYearsApi.prepareClosing(fiscalYear.id)
    await load()
  } catch {
    errorMessage.value =
      'Failed to prepare Fiscal Year closing. Every Fiscal Period must be Closed and no Journal Entry referencing this year may still be Draft.'
  } finally {
    busy.value = false
  }
}

function openDetail(fiscalYear: FiscalYearDto) {
  router.push({ name: 'finance-fiscal-year-detail', params: { id: fiscalYear.id } })
}

function statusSeverity(status: string): 'success' | 'warn' | 'secondary' {
  switch (status) {
    case 'Open':
      return 'success'
    case 'PendingClose':
      return 'warn'
    default:
      return 'secondary'
  }
}

onMounted(load)
</script>

<template>
  <div class="fiscal-year-list">
    <div class="fiscal-year-list__header">
      <h1>Fiscal Years</h1>
      <Button
        v-if="auth.hasPermission('Finance.FiscalYear.Create')"
        label="Open Fiscal Year"
        icon="pi pi-plus"
        @click="openCreateDialog"
      />
    </div>

    <p class="fiscal-year-list__hint">
      A Fiscal Year owns evenly-spaced Fiscal Periods generated at Open time. Journal Entries may only post
      into a Period whose own Status is Open. Prepare Closing is a readiness check only - it does not close
      the year (Financial Closing is a future feature).
    </p>

    <p v-if="errorMessage" class="fiscal-year-list__error">{{ errorMessage }}</p>

    <DataTable :value="fiscalYears" :loading="loading" dataKey="id">
      <Column field="code" header="Code" />
      <Column field="startDate" header="Start Date" />
      <Column field="endDate" header="End Date" />
      <Column header="Periods">
        <template #body="{ data }">{{ data.periods.length }}</template>
      </Column>
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="statusSeverity(data.status)" />
        </template>
      </Column>
      <Column header="Actions">
        <template #body="{ data }">
          <div class="fiscal-year-list__actions">
            <Button label="View" size="small" text @click="openDetail(data)" />
            <Button
              v-if="auth.hasPermission('Finance.FiscalYear.PrepareClosing') && data.status === 'Open'"
              label="Prepare Closing"
              size="small"
              text
              severity="warn"
              :loading="busy"
              @click="prepareClosing(data)"
            />
          </div>
        </template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showCreateDialog" header="Open Fiscal Year" modal :style="{ width: '28rem' }">
      <div class="fiscal-year-list__field">
        <label for="code">Code</label>
        <InputText id="code" v-model="createForm.code" placeholder="e.g. FY2026" />
      </div>
      <div class="fiscal-year-list__row">
        <div class="fiscal-year-list__field">
          <label for="startDate">Start Date</label>
          <DatePicker id="startDate" v-model="createForm.startDateInput" showIcon />
        </div>
        <div class="fiscal-year-list__field">
          <label for="endDate">End Date</label>
          <DatePicker id="endDate" v-model="createForm.endDateInput" showIcon />
        </div>
      </div>
      <div class="fiscal-year-list__field">
        <label for="periodCount">Period Count</label>
        <InputNumber id="periodCount" v-model="createForm.periodCount" :min="1" :max="24" showButtons />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showCreateDialog = false" />
        <Button label="Save" :loading="saving" @click="save" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.fiscal-year-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.fiscal-year-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.fiscal-year-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.fiscal-year-list__actions {
  display: flex;
  gap: 0.25rem;
  flex-wrap: wrap;
}
.fiscal-year-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.fiscal-year-list__row {
  display: flex;
  gap: 0.75rem;
}
.fiscal-year-list__row .fiscal-year-list__field {
  flex: 1;
}
</style>
