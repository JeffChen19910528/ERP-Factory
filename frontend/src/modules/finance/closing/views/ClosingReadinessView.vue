<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Textarea from 'primevue/textarea'
import { fiscalYearsApi } from '../../fiscal-years/api'
import { periodClosingsApi, yearEndClosingsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import { checklistResultSeverity } from '../status'
import type { FiscalPeriodDto, FiscalYearDto } from '../../fiscal-years/types'
import type { ClosingReadinessDto, ClosingType, YearEndClosingReadinessDto } from '../types'

/**
 * Runs RunClosingReadinessQuery/RunYearEndClosingReadinessQuery for a selected Period or Year, renders the
 * Checklist (Period) or the single derived Year-level check, then offers "Create Closing" which persists a
 * Draft PeriodClosing/YearEndClosing. Checklist overrides for Failed items are entered on the resulting
 * Draft's own Detail page, not here - CreatePeriodClosingCommand itself takes no override argument (only
 * SubmitPeriodClosingCommand does), since an override only ever means something against a persisted
 * Checklist row's own Id, which does not exist until the Draft itself does
 * (docs/specifications/usecases/finance/FinancialClosing.md, Business Rule 4).
 */

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()

const type = computed(() => (route.query.type === 'Year' ? 'Year' : 'Period'))
const targetId = computed(() => String(route.query.id ?? ''))

const fiscalYears = ref<FiscalYearDto[]>([])
const targetPeriod = ref<FiscalPeriodDto | null>(null)
const targetYear = ref<FiscalYearDto | null>(null)

const periodReadiness = ref<ClosingReadinessDto | null>(null)
const yearReadiness = ref<YearEndClosingReadinessDto | null>(null)

const reason = ref('')
const loading = ref(false)
const creating = ref(false)
const errorMessage = ref<string | null>(null)

/** Open -> offer Close; Closed/Locked -> offer Reopen (edge case: Financial Closing's own Submit guard
 * treats Open or Locked as valid predecessors for a PeriodClose attempt, only Closed itself is rejected -
 * see the spec's own Edge Cases). */
const closingType = computed<ClosingType>(() => {
  if (type.value === 'Year') {
    return targetYear.value?.status === 'Open' ? 'YearClose' : 'YearReopen'
  }
  return targetPeriod.value?.status === 'Closed' ? 'PeriodReopen' : 'PeriodClose'
})

const canCreate = computed(
  () =>
    reason.value.trim().length > 0 &&
    (type.value === 'Year'
      ? auth.hasPermission('Finance.YearEndClosing.Create')
      : auth.hasPermission('Finance.PeriodClosing.Create'))
)

async function load() {
  loading.value = true
  errorMessage.value = null
  try {
    const years = await fiscalYearsApi.search(1, 100)
    fiscalYears.value = years.items

    if (type.value === 'Year') {
      targetYear.value = fiscalYears.value.find((y) => y.id === targetId.value) ?? null
      yearReadiness.value = await yearEndClosingsApi.getReadiness(targetId.value)
    } else {
      for (const year of fiscalYears.value) {
        const found = year.periods.find((p) => p.id === targetId.value)
        if (found) {
          targetPeriod.value = found
          targetYear.value = year
          break
        }
      }
      periodReadiness.value = await periodClosingsApi.getReadiness(targetId.value)
    }
  } catch {
    errorMessage.value = 'Failed to load Closing Readiness for this Fiscal Period/Year.'
  } finally {
    loading.value = false
  }
}

async function createClosing() {
  creating.value = true
  errorMessage.value = null
  try {
    if (type.value === 'Year') {
      const id = await yearEndClosingsApi.create({
        fiscalYearId: targetId.value,
        closingType: closingType.value,
        reason: reason.value
      })
      router.push({ name: 'finance-year-end-closing-detail', params: { id } })
    } else {
      const id = await periodClosingsApi.create({
        fiscalPeriodId: targetId.value,
        closingType: closingType.value,
        reason: reason.value
      })
      router.push({ name: 'finance-period-closing-detail', params: { id } })
    }
  } catch {
    errorMessage.value =
      'Failed to create the Closing attempt. Another attempt may already be Pending Approval for this Fiscal Period/Year (PERIOD_CLOSING_ALREADY_PENDING/YEAR_END_CLOSING_ALREADY_PENDING), or its current Status no longer permits this transition.'
  } finally {
    creating.value = false
  }
}

onMounted(load)
</script>

<template>
  <div class="closing-readiness">
    <h1>Closing Readiness</h1>

    <p class="closing-readiness__notice">
      <i class="pi pi-shield" /> This screen is decision support only. The server independently re-validates
      every closing restriction at Submit and at Execute - this UI is never the sole enforcement mechanism.
    </p>

    <p v-if="errorMessage" class="closing-readiness__error">{{ errorMessage }}</p>

    <template v-if="type === 'Period' && targetPeriod">
      <dl class="closing-readiness__meta">
        <dt>Fiscal Year</dt>
        <dd>{{ targetYear?.code }}</dd>
        <dt>Fiscal Period</dt>
        <dd>#{{ targetPeriod.periodNumber }} ({{ targetPeriod.startDate }} to {{ targetPeriod.endDate }})</dd>
        <dt>Current Status</dt>
        <dd><Tag :value="targetPeriod.status" /></dd>
        <dt>Proposed Attempt</dt>
        <dd><Tag :value="closingType" severity="info" /></dd>
      </dl>

      <h2>Checklist</h2>
      <DataTable :value="periodReadiness?.checklist ?? []" :loading="loading" dataKey="itemType">
        <Column field="itemType" header="Item" />
        <Column header="Result">
          <template #body="{ data }">
            <Tag :value="data.result" :severity="checklistResultSeverity(data.result)" />
          </template>
        </Column>
        <Column field="detail" header="Detail" />
      </DataTable>
    </template>

    <template v-else-if="type === 'Year' && targetYear">
      <dl class="closing-readiness__meta">
        <dt>Fiscal Year</dt>
        <dd>{{ targetYear.code }}</dd>
        <dt>Current Status</dt>
        <dd><Tag :value="targetYear.status" /></dd>
        <dt>Proposed Attempt</dt>
        <dd><Tag :value="closingType" severity="info" /></dd>
      </dl>

      <h2>Year-End Readiness</h2>
      <p class="closing-readiness__hint">
        Year-End Closing's own checklist is a single derived check, not a repeat of the Period checklist
        table: every Fiscal Period in the Year must already have reached Closed via its own Executed
        PeriodClose attempt.
      </p>
      <dl class="closing-readiness__meta" v-if="yearReadiness">
        <dt>Every Period Closed</dt>
        <dd>
          <Tag
            :value="yearReadiness.everyPeriodClosed ? 'Yes' : 'No'"
            :severity="yearReadiness.everyPeriodClosed ? 'success' : 'danger'"
          />
        </dd>
        <dt>Every Period has an Executed PeriodClose</dt>
        <dd>
          <Tag
            :value="yearReadiness.everyPeriodHasExecutedPeriodClose ? 'Yes' : 'No'"
            :severity="yearReadiness.everyPeriodHasExecutedPeriodClose ? 'success' : 'danger'"
          />
        </dd>
        <dt>Ready</dt>
        <dd>
          <Tag :value="yearReadiness.isReady ? 'Ready' : 'Not Ready'" :severity="yearReadiness.isReady ? 'success' : 'danger'" />
        </dd>
      </dl>
    </template>

    <h2>Create Closing</h2>
    <p class="closing-readiness__hint">
      Creates a Draft {{ type === 'Year' ? 'Year-End Closing' : 'Period Closing' }} record with this Checklist
      persisted as a snapshot. A Failed item with no override still blocks Submit - overrides are entered on
      the Draft's own Detail page next, against that persisted Checklist row.
    </p>
    <div class="closing-readiness__field">
      <label for="reason">Reason</label>
      <Textarea id="reason" v-model="reason" rows="3" placeholder="Closing / Reopen Reason" />
    </div>
    <Button label="Create Closing" :disabled="!canCreate" :loading="creating" @click="createClosing" />
  </div>
</template>

<style scoped>
.closing-readiness {
  max-width: 56rem;
}
.closing-readiness__notice {
  background: var(--p-yellow-50, #fffbeb);
  border: 1px solid var(--p-yellow-200, #fde68a);
  border-radius: 0.375rem;
  padding: 0.5rem 0.75rem;
  color: var(--p-yellow-800, #92400e);
  display: flex;
  align-items: center;
  gap: 0.5rem;
  margin-bottom: 1rem;
}
.closing-readiness__error {
  color: var(--p-red-500, #e24c4c);
}
.closing-readiness__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.closing-readiness__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
}
.closing-readiness__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin: 0.75rem 0;
  max-width: 32rem;
}
</style>
