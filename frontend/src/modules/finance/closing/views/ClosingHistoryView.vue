<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import { periodClosingsApi, yearEndClosingsApi } from '../api'
import { closingStatusSeverity } from '../status'
import { CLOSING_STATUSES, PERIOD_CLOSING_TYPES, YEAR_END_CLOSING_TYPES, type ClosingStatus, type ClosingType } from '../types'
import type { PeriodClosingDto, YearEndClosingDto } from '../types'

/**
 * Closing History is not a third aggregate - it is a search over PeriodClosing/YearEndClosing themselves,
 * which are already the append-only history (every attempt a new row, nothing overwritten -
 * docs/specifications/usecases/finance/FinancialClosing.md, Domain Model). This view is that search,
 * filterable by FiscalPeriod/FiscalYear/ClosingType/Status.
 */

const route = useRoute()
const router = useRouter()

const periodClosings = ref<PeriodClosingDto[]>([])
const yearEndClosings = ref<YearEndClosingDto[]>([])
const loadingPeriods = ref(false)
const loadingYears = ref(false)

const periodFilter = ref({
  fiscalPeriodId: (route.query.fiscalPeriodId as string) || '',
  closingType: null as ClosingType | null,
  status: null as ClosingStatus | null
})

const yearFilter = ref({
  fiscalYearId: (route.query.fiscalYearId as string) || '',
  closingType: null as ClosingType | null,
  status: null as ClosingStatus | null
})

async function loadPeriodClosings() {
  loadingPeriods.value = true
  try {
    const result = await periodClosingsApi.search(1, 100, {
      fiscalPeriodId: periodFilter.value.fiscalPeriodId || undefined,
      status: periodFilter.value.status || undefined
    })
    periodClosings.value = periodFilter.value.closingType
      ? result.items.filter((c) => c.closingType === periodFilter.value.closingType)
      : result.items
  } finally {
    loadingPeriods.value = false
  }
}

async function loadYearEndClosings() {
  loadingYears.value = true
  try {
    const result = await yearEndClosingsApi.search(1, 100, {
      fiscalYearId: yearFilter.value.fiscalYearId || undefined,
      status: yearFilter.value.status || undefined
    })
    yearEndClosings.value = yearFilter.value.closingType
      ? result.items.filter((c) => c.closingType === yearFilter.value.closingType)
      : result.items
  } finally {
    loadingYears.value = false
  }
}

function openPeriodClosing(closing: PeriodClosingDto) {
  router.push({ name: 'finance-period-closing-detail', params: { id: closing.id } })
}

function openYearEndClosing(closing: YearEndClosingDto) {
  router.push({ name: 'finance-year-end-closing-detail', params: { id: closing.id } })
}

watch(() => route.query.fiscalYearId, (value) => {
  yearFilter.value.fiscalYearId = (value as string) || ''
  loadYearEndClosings()
})

watch(() => route.query.fiscalPeriodId, (value) => {
  periodFilter.value.fiscalPeriodId = (value as string) || ''
  loadPeriodClosings()
})

onMounted(() => {
  loadPeriodClosings()
  loadYearEndClosings()
})
</script>

<template>
  <div class="closing-history">
    <h1>Closing History</h1>
    <p class="closing-history__hint">
      Every Period/Year Closing or Reopen attempt ever made - Draft, Pending Approval, Approved, Rejected or
      Executed. Nothing here is ever deleted; a re-attempt is always a new row.
    </p>

    <h2>Period Closings</h2>
    <div class="closing-history__filters">
      <InputText v-model="periodFilter.fiscalPeriodId" placeholder="Fiscal Period Id" @change="loadPeriodClosings" />
      <Select
        v-model="periodFilter.closingType" :options="PERIOD_CLOSING_TYPES" placeholder="All Types" showClear
        @change="loadPeriodClosings"
      />
      <Select
        v-model="periodFilter.status" :options="CLOSING_STATUSES" placeholder="All Statuses" showClear
        @change="loadPeriodClosings"
      />
    </div>
    <DataTable :value="periodClosings" :loading="loadingPeriods" dataKey="id">
      <Column field="fiscalPeriodId" header="Fiscal Period Id" />
      <Column field="closingType" header="Type" />
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="closingStatusSeverity(data.status)" />
        </template>
      </Column>
      <Column header="Has Exceptions">
        <template #body="{ data }">
          <Tag v-if="data.hasExceptions" value="Yes" severity="warn" />
          <span v-else>No</span>
        </template>
      </Column>
      <Column field="reason" header="Reason" />
      <Column field="createdAt" header="Created" />
      <Column header="Actions">
        <template #body="{ data }">
          <Button label="View" size="small" text @click="openPeriodClosing(data)" />
        </template>
      </Column>
    </DataTable>

    <h2>Year-End Closings</h2>
    <div class="closing-history__filters">
      <InputText v-model="yearFilter.fiscalYearId" placeholder="Fiscal Year Id" @change="loadYearEndClosings" />
      <Select
        v-model="yearFilter.closingType" :options="YEAR_END_CLOSING_TYPES" placeholder="All Types" showClear
        @change="loadYearEndClosings"
      />
      <Select
        v-model="yearFilter.status" :options="CLOSING_STATUSES" placeholder="All Statuses" showClear
        @change="loadYearEndClosings"
      />
    </div>
    <DataTable :value="yearEndClosings" :loading="loadingYears" dataKey="id">
      <Column field="fiscalYearId" header="Fiscal Year Id" />
      <Column field="closingType" header="Type" />
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="closingStatusSeverity(data.status)" />
        </template>
      </Column>
      <Column field="reason" header="Reason" />
      <Column field="createdAt" header="Created" />
      <Column header="Actions">
        <template #body="{ data }">
          <Button label="View" size="small" text @click="openYearEndClosing(data)" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.closing-history__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 56rem;
  margin-bottom: 1rem;
}
.closing-history__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
h2 {
  margin-top: 2rem;
}
</style>
