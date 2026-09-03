<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { fiscalYearsApi } from '../../fiscal-years/api'
import { periodClosingsApi, yearEndClosingsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import { closingStatusSeverity } from '../status'
import type { FiscalPeriodDto, FiscalYearDto } from '../../fiscal-years/types'
import type { PeriodClosingDto, YearEndClosingDto } from '../types'

/**
 * Financial Closing's own overview - Fiscal Periods/Years for the Company with their current Status, an
 * entry point into Closing Readiness for whichever transition (Close/Reopen) that Status permits, and a
 * link into any in-flight (Draft/PendingApproval) Closing attempt already open for that Period/Year. This
 * is deliberately a thin, additive companion to the existing Fiscal Year detail page (which keeps its own
 * direct Close/Lock/Reopen buttons unchanged) - not a replacement for it.
 */

const router = useRouter()
const auth = useAuthStore()

const fiscalYears = ref<FiscalYearDto[]>([])
const inFlightPeriodClosings = ref<PeriodClosingDto[]>([])
const inFlightYearEndClosings = ref<YearEndClosingDto[]>([])
const loading = ref(false)

async function load() {
  loading.value = true
  try {
    const years = await fiscalYearsApi.search(1, 100)
    fiscalYears.value = years.items

    const [draftPeriods, pendingPeriods, draftYears, pendingYears] = await Promise.all([
      periodClosingsApi.search(1, 200, { status: 'Draft' }),
      periodClosingsApi.search(1, 200, { status: 'PendingApproval' }),
      yearEndClosingsApi.search(1, 200, { status: 'Draft' }),
      yearEndClosingsApi.search(1, 200, { status: 'PendingApproval' })
    ])
    inFlightPeriodClosings.value = [...draftPeriods.items, ...pendingPeriods.items]
    inFlightYearEndClosings.value = [...draftYears.items, ...pendingYears.items]
  } finally {
    loading.value = false
  }
}

function inFlightForPeriod(periodId: string): PeriodClosingDto | undefined {
  return inFlightPeriodClosings.value.find((c) => c.fiscalPeriodId === periodId)
}

function inFlightForYear(yearId: string): YearEndClosingDto | undefined {
  return inFlightYearEndClosings.value.find((c) => c.fiscalYearId === yearId)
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

function openPeriodReadiness(period: FiscalPeriodDto) {
  router.push({ name: 'finance-closing-readiness', query: { type: 'Period', id: period.id } })
}

function openYearReadiness(year: FiscalYearDto) {
  router.push({ name: 'finance-closing-readiness', query: { type: 'Year', id: year.id } })
}

function openPeriodClosing(closing: PeriodClosingDto) {
  router.push({ name: 'finance-period-closing-detail', params: { id: closing.id } })
}

function openYearEndClosing(closing: YearEndClosingDto) {
  router.push({ name: 'finance-year-end-closing-detail', params: { id: closing.id } })
}

/** Every FiscalPeriod row across every FiscalYear, flattened for one table with its own Year code alongside. */
const periodRows = ref<Array<{ year: FiscalYearDto; period: FiscalPeriodDto }>>([])

function rebuildPeriodRows() {
  periodRows.value = fiscalYears.value.flatMap((year) => year.periods.map((period) => ({ year, period })))
}

onMounted(async () => {
  await load()
  rebuildPeriodRows()
})
</script>

<template>
  <div class="closing-dashboard">
    <h1>Financial Closing</h1>
    <p class="closing-dashboard__hint">
      An overview of every Fiscal Period/Year's current Status with an entry point into Closing Readiness.
      Financial Closing is a control/orchestration capability only - it never posts a Journal Entry and
      never touches a balance. Every restriction shown here (an outstanding Checklist item, an already
      Pending attempt, the wrong Status to Close/Reopen from) is re-checked and enforced by the server at
      every step - this dashboard is a convenience, never the enforcement mechanism itself.
    </p>

    <div class="closing-dashboard__links">
      <router-link :to="{ name: 'finance-closing-history' }">View Closing History</router-link>
    </div>

    <h2>Fiscal Years</h2>
    <DataTable :value="fiscalYears" :loading="loading" dataKey="id">
      <Column field="code" header="Fiscal Year" />
      <Column field="startDate" header="Start Date" />
      <Column field="endDate" header="End Date" />
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="yearStatusSeverity(data.status)" />
        </template>
      </Column>
      <Column header="In-Flight Closing">
        <template #body="{ data }">
          <Button
            v-if="inFlightForYear(data.id)"
            :label="`${inFlightForYear(data.id)!.closingType} - ${inFlightForYear(data.id)!.status}`"
            size="small"
            text
            @click="openYearEndClosing(inFlightForYear(data.id)!)"
          />
          <span v-else>-</span>
        </template>
      </Column>
      <Column header="Actions">
        <template #body="{ data }">
          <div class="closing-dashboard__row-actions">
            <Button
              v-if="auth.hasPermission('Finance.ClosingReadiness.Read') && !inFlightForYear(data.id)"
              :label="data.status === 'Open' ? 'Run Year-End Readiness (Close)' : 'Run Year-End Readiness (Reopen)'"
              size="small"
              outlined
              @click="openYearReadiness(data)"
            />
            <router-link :to="{ name: 'finance-fiscal-year-detail', params: { id: data.id } }">Open</router-link>
          </div>
        </template>
      </Column>
    </DataTable>

    <h2>Fiscal Periods</h2>
    <DataTable :value="periodRows" dataKey="period.id">
      <Column header="Fiscal Year">
        <template #body="{ data }">{{ data.year.code }}</template>
      </Column>
      <Column header="#">
        <template #body="{ data }">{{ data.period.periodNumber }}</template>
      </Column>
      <Column header="Start Date">
        <template #body="{ data }">{{ data.period.startDate }}</template>
      </Column>
      <Column header="End Date">
        <template #body="{ data }">{{ data.period.endDate }}</template>
      </Column>
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.period.status" :severity="periodStatusSeverity(data.period.status)" />
        </template>
      </Column>
      <Column header="In-Flight Closing">
        <template #body="{ data }">
          <Button
            v-if="inFlightForPeriod(data.period.id)"
            :label="`${inFlightForPeriod(data.period.id)!.closingType} - ${inFlightForPeriod(data.period.id)!.status}`"
            size="small"
            text
            @click="openPeriodClosing(inFlightForPeriod(data.period.id)!)"
          />
          <span v-else>-</span>
        </template>
      </Column>
      <Column header="Actions">
        <template #body="{ data }">
          <Button
            v-if="auth.hasPermission('Finance.ClosingReadiness.Read') && !inFlightForPeriod(data.period.id)"
            :label="data.period.status === 'Open' ? 'Run Readiness (Close)' : 'Run Readiness (Reopen)'"
            size="small"
            outlined
            @click="openPeriodReadiness(data.period)"
          />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.closing-dashboard__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 60rem;
  margin-bottom: 1rem;
}
.closing-dashboard__links {
  margin-bottom: 1.5rem;
}
.closing-dashboard__row-actions {
  display: flex;
  gap: 0.75rem;
  align-items: center;
  flex-wrap: wrap;
}
h2 {
  margin-top: 2rem;
}
</style>
