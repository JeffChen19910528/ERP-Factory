<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import DatePicker from 'primevue/datepicker'
import { depreciationSchedulesApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { DepreciationSchedulePeriodDto, DepreciationScheduleDto } from '../types'

const route = useRoute()
const auth = useAuthStore()
const id = route.params.id as string

const schedule = ref<DepreciationScheduleDto | null>(null)
const busy = ref(false)
const errorMessage = ref<string | null>(null)

function todayIso(): string {
  return new Date().toISOString().slice(0, 10)
}

function toIsoDate(date: Date | null): string {
  return date ? date.toISOString().slice(0, 10) : todayIso()
}

async function load() {
  schedule.value = await depreciationSchedulesApi.getById(id)
}

// --- Suspend ---
async function suspend() {
  busy.value = true
  errorMessage.value = null
  try {
    await depreciationSchedulesApi.suspend(id)
    await load()
  } catch {
    errorMessage.value = 'Failed to Suspend Depreciation Schedule. It must be Active.'
  } finally {
    busy.value = false
  }
}

// --- Add Adjustment ---
const showAdjustmentDialog = ref(false)
const adjustmentForm = reactive({
  amount: null as number | null,
  reason: '',
  periodDateInput: new Date()
})

function openAdjustmentDialog() {
  adjustmentForm.amount = null
  adjustmentForm.reason = ''
  adjustmentForm.periodDateInput = new Date()
  errorMessage.value = null
  showAdjustmentDialog.value = true
}

async function addAdjustment() {
  busy.value = true
  errorMessage.value = null
  try {
    await depreciationSchedulesApi.createAdjustment(id, {
      amount: adjustmentForm.amount ?? 0,
      reason: adjustmentForm.reason,
      periodDate: toIsoDate(adjustmentForm.periodDateInput)
    })
    showAdjustmentDialog.value = false
    await load()
  } catch {
    errorMessage.value = 'Failed to add Adjustment. The Depreciation Schedule must be Active, and a Reason is required.'
  } finally {
    busy.value = false
  }
}

// --- Reverse Period ---
const showReverseDialog = ref(false)
const reversingPeriod = ref<DepreciationSchedulePeriodDto | null>(null)
const reversalPostingDateInput = ref(new Date())

function openReverseDialog(period: DepreciationSchedulePeriodDto) {
  reversingPeriod.value = period
  reversalPostingDateInput.value = new Date()
  errorMessage.value = null
  showReverseDialog.value = true
}

async function reversePeriod() {
  if (!reversingPeriod.value) return
  busy.value = true
  errorMessage.value = null
  try {
    await depreciationSchedulesApi.reversePeriod(id, reversingPeriod.value.id, {
      depreciationScheduleId: id,
      reversalPostingDate: toIsoDate(reversalPostingDateInput.value)
    })
    showReverseDialog.value = false
    await load()
  } catch {
    errorMessage.value = 'Failed to Reverse Period. Only a Posted period can be Reversed.'
  } finally {
    busy.value = false
  }
}

function statusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
  switch (status) {
    case 'Active':
    case 'Posted':
      return 'success'
    case 'FullyDepreciated':
      return 'info'
    case 'Suspended':
    case 'Reversed':
      return 'secondary'
    case 'Superseded':
      return 'secondary'
    case 'Adjusted':
      return 'warn'
    default:
      return 'warn'
  }
}

onMounted(load)
</script>

<template>
  <div v-if="schedule" class="depreciation-schedule-detail">
    <div class="depreciation-schedule-detail__header">
      <h1>Depreciation Schedule</h1>
      <Tag :value="schedule.status" :severity="statusSeverity(schedule.status)" />
    </div>

    <p v-if="errorMessage" class="depreciation-schedule-detail__error">{{ errorMessage }}</p>

    <dl class="depreciation-schedule-detail__meta">
      <dt>Fixed Asset</dt>
      <dd>
        <router-link :to="`/finance/fixed-assets/${schedule.fixedAssetId}`">{{ schedule.fixedAssetId }}</router-link>
      </dd>
      <dt>Asset Category</dt>
      <dd>{{ schedule.assetCategoryId }}</dd>
      <dt>Method</dt>
      <dd>{{ schedule.method }}</dd>
      <dt>Depreciable Base</dt>
      <dd>{{ schedule.depreciableBase }}</dd>
      <dt>Residual Value</dt>
      <dd>{{ schedule.residualValue }}</dd>
      <dt>Useful Life (Months)</dt>
      <dd>{{ schedule.usefulLifeMonths ?? '-' }}</dd>
      <dt>Depreciation Rate</dt>
      <dd>{{ schedule.depreciationRate ?? '-' }}</dd>
      <dt>Total Production Units</dt>
      <dd>{{ schedule.totalProductionUnits ?? '-' }}</dd>
      <dt>Start / End Date</dt>
      <dd>{{ schedule.depreciationStartDate }} / {{ schedule.depreciationEndDate ?? '-' }}</dd>
      <dt>Frequency</dt>
      <dd>{{ schedule.frequency }}</dd>
      <dt>Accumulated Depreciation</dt>
      <dd>{{ schedule.accumulatedDepreciation }}</dd>
      <dt>Net Book Value</dt>
      <dd>{{ schedule.netBookValue }}</dd>
    </dl>

    <div class="depreciation-schedule-detail__actions">
      <Button
        v-if="schedule.status === 'Active' && auth.hasPermission('Finance.DepreciationSchedule.Suspend')"
        label="Suspend"
        severity="secondary"
        :loading="busy"
        @click="suspend"
      />
      <Button
        v-if="schedule.status === 'Active' && auth.hasPermission('Finance.DepreciationSchedule.Adjust')"
        label="Add Adjustment"
        severity="secondary"
        :loading="busy"
        @click="openAdjustmentDialog"
      />
    </div>

    <h2>Periods</h2>
    <DataTable :value="schedule.periods" dataKey="id">
      <Column field="periodNumber" header="#" />
      <Column field="periodStartDate" header="Start Date" />
      <Column header="End Date">
        <template #body="{ data }">{{ data.periodEndDate ?? '-' }}</template>
      </Column>
      <Column field="depreciationAmount" header="Depreciation Amount" />
      <Column field="accumulatedDepreciationAsOf" header="Accumulated Depreciation" />
      <Column field="netBookValueAsOf" header="Net Book Value" />
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="statusSeverity(data.status)" />
          <span v-if="data.isAdjustment" title="Adjustment">*</span>
        </template>
      </Column>
      <Column header="Voucher">
        <template #body="{ data }">
          <router-link v-if="data.voucherId" :to="`/finance/vouchers/${data.voucherId}`">{{ data.voucherId }}</router-link>
          <span v-else>-</span>
        </template>
      </Column>
      <Column header="Actions">
        <template #body="{ data }">
          <Button
            v-if="data.status === 'Posted' && auth.hasPermission('Finance.DepreciationRun.Reverse')"
            label="Reverse"
            size="small"
            severity="danger"
            text
            @click="openReverseDialog(data)"
          />
        </template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showAdjustmentDialog" header="Add Adjustment" modal :style="{ width: '26rem' }">
      <p class="depreciation-schedule-detail__hint">
        A manual Adjustment creates its own extra Period on this Schedule, posted immediately - it does not
        replace a scheduled Period.
      </p>
      <div class="depreciation-schedule-detail__field">
        <label for="adjustmentAmount">Amount</label>
        <InputNumber id="adjustmentAmount" v-model="adjustmentForm.amount" mode="decimal" :minFractionDigits="2" />
      </div>
      <div class="depreciation-schedule-detail__field">
        <label for="adjustmentReason">Reason</label>
        <InputText id="adjustmentReason" v-model="adjustmentForm.reason" />
      </div>
      <div class="depreciation-schedule-detail__field">
        <label for="adjustmentPeriodDate">Period Date</label>
        <DatePicker id="adjustmentPeriodDate" v-model="adjustmentForm.periodDateInput" showIcon />
      </div>
      <template #footer>
        <Button label="Cancel" text @click="showAdjustmentDialog = false" />
        <Button label="Add" :loading="busy" @click="addAdjustment" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showReverseDialog" header="Reverse Period" modal :style="{ width: '24rem' }">
      <p class="depreciation-schedule-detail__hint">
        Reversing Period #{{ reversingPeriod?.periodNumber }} posts a reversing Voucher and marks it Reversed.
      </p>
      <div class="depreciation-schedule-detail__field">
        <label for="reversalPostingDate">Reversal Posting Date</label>
        <DatePicker id="reversalPostingDate" v-model="reversalPostingDateInput" showIcon />
      </div>
      <template #footer>
        <Button label="Cancel" text @click="showReverseDialog = false" />
        <Button label="Reverse" severity="danger" :loading="busy" @click="reversePeriod" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.depreciation-schedule-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.depreciation-schedule-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.depreciation-schedule-detail__error {
  color: var(--p-red-500, #e24c4c);
}
.depreciation-schedule-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin: 1rem 0;
  flex-wrap: wrap;
}
.depreciation-schedule-detail__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 24rem;
}
.depreciation-schedule-detail__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
</style>
