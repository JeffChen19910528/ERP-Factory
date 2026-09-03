<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { fiscalYearsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { FiscalPeriodDto, FiscalYearDto } from '../types'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const id = route.params.id as string

/** Financial Closing's own orchestrated Close/Reopen (readiness -> Draft -> approval -> Executed) is a
 * separate, more sensitive path than the direct Close/Lock/Reopen buttons below, which remain unchanged
 * (docs/specifications/usecases/finance/FinancialClosing.md). This link only ever routes into that
 * separate module - it never bypasses or duplicates its own permission/status checks. */
function openPeriodReadiness(periodId: string) {
  router.push({ name: 'finance-closing-readiness', query: { type: 'Period', id: periodId } })
}

function openYearReadiness() {
  router.push({ name: 'finance-closing-readiness', query: { type: 'Year', id } })
}

const fiscalYear = ref<FiscalYearDto | null>(null)
const busy = ref(false)
const errorMessage = ref<string | null>(null)

async function load() {
  fiscalYear.value = await fiscalYearsApi.getById(id)
}

async function runAction(action: () => Promise<void>) {
  busy.value = true
  errorMessage.value = null
  try {
    await action()
    await load()
  } catch {
    errorMessage.value = 'Action failed - the Fiscal Period may have changed since it was loaded, or the transition is no longer valid from its current Status.'
  } finally {
    busy.value = false
  }
}

const closePeriod = (periodId: string) => runAction(() => fiscalYearsApi.closePeriod(id, periodId))
const lockPeriod = (periodId: string) => runAction(() => fiscalYearsApi.lockPeriod(id, periodId))
const reopenPeriod = (periodId: string) => runAction(() => fiscalYearsApi.reopenPeriod(id, periodId))

function yearStatusSeverity(status: string): 'success' | 'warn' | 'danger' | 'secondary' {
  switch (status) {
    case 'Open':
      return 'success'
    case 'PendingClose':
      return 'warn'
    case 'Closed':
      return 'danger'
    default:
      return 'secondary'
  }
}

function periodStatusSeverity(status: string): 'success' | 'warn' | 'danger' | 'secondary' {
  switch (status) {
    case 'Open':
      return 'success'
    case 'Locked':
      return 'warn'
    case 'Closed':
      return 'danger'
    default:
      return 'secondary'
  }
}

function canClose(period: FiscalPeriodDto): boolean {
  return period.status === 'Open' || period.status === 'Locked'
}

function canLock(period: FiscalPeriodDto): boolean {
  return period.status === 'Open'
}

function canReopen(period: FiscalPeriodDto): boolean {
  return period.status === 'Locked' || period.status === 'Closed'
}

onMounted(load)
</script>

<template>
  <div v-if="fiscalYear" class="fiscal-year-detail">
    <div class="fiscal-year-detail__header">
      <h1>{{ fiscalYear.code }}</h1>
      <Tag :value="fiscalYear.status" :severity="yearStatusSeverity(fiscalYear.status)" />
    </div>

    <p v-if="errorMessage" class="fiscal-year-detail__error">{{ errorMessage }}</p>

    <dl class="fiscal-year-detail__meta">
      <dt>Start Date</dt>
      <dd>{{ fiscalYear.startDate }}</dd>
      <dt>End Date</dt>
      <dd>{{ fiscalYear.endDate }}</dd>
    </dl>

    <div class="fiscal-year-detail__actions">
      <Button
        v-if="auth.hasPermission('Finance.ClosingReadiness.Read')"
        label="Year-End Closing Readiness"
        size="small"
        outlined
        icon="pi pi-verified"
        @click="openYearReadiness"
      />
      <router-link :to="{ name: 'finance-closing-history', query: { fiscalYearId: id } }">
        View Closing History
      </router-link>
    </div>

    <h2>Fiscal Periods</h2>
    <DataTable :value="fiscalYear.periods" dataKey="id">
      <Column field="periodNumber" header="#" />
      <Column field="startDate" header="Start Date" />
      <Column field="endDate" header="End Date" />
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="periodStatusSeverity(data.status)" />
        </template>
      </Column>
      <Column header="Actions">
        <template #body="{ data }">
          <div class="fiscal-year-detail__actions">
            <Button
              v-if="canClose(data) && auth.hasPermission('Finance.FiscalPeriod.Close')"
              label="Close"
              size="small"
              text
              :loading="busy"
              @click="closePeriod(data.id)"
            />
            <Button
              v-if="canLock(data) && auth.hasPermission('Finance.FiscalPeriod.Lock')"
              label="Lock"
              size="small"
              text
              severity="warn"
              :loading="busy"
              @click="lockPeriod(data.id)"
            />
            <Button
              v-if="canReopen(data) && auth.hasPermission('Finance.FiscalPeriod.Reopen')"
              label="Reopen"
              size="small"
              text
              severity="danger"
              :loading="busy"
              @click="reopenPeriod(data.id)"
            />
            <Button
              v-if="auth.hasPermission('Finance.ClosingReadiness.Read')"
              label="Closing Readiness"
              size="small"
              text
              icon="pi pi-verified"
              @click="openPeriodReadiness(data.id)"
            />
          </div>
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.fiscal-year-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.fiscal-year-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.fiscal-year-detail__error {
  color: var(--p-red-500, #e24c4c);
}
.fiscal-year-detail__actions {
  display: flex;
  gap: 0.25rem;
  flex-wrap: wrap;
}
</style>
