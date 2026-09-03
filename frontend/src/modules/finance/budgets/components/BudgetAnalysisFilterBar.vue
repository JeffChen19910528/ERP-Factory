<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import Select from 'primevue/select'
import InputText from 'primevue/inputtext'
import { budgetsApi } from '../api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import { BUDGET_CATEGORIES, type BudgetDefinitionDto } from '../types'
import type { FiscalYearDto } from '../../fiscal-years/types'

/**
 * The filter bar shared by Budget vs Actual, Utilization and Variance. All three are pure projections over
 * the identical Budget/Actual pair (docs/specifications/usecases/finance/BudgetManagement.md, Business Rules
 * 8-10), so they take the identical filter shape and this bar is written once rather than three times.
 */
const props = defineProps<{ budgetDefinitionId: string }>()

const budgetVersionId = defineModel<string | null>('budgetVersionId', { default: null })
const fiscalPeriodId = defineModel<string | null>('fiscalPeriodId', { default: null })
const departmentId = defineModel<string | null>('departmentId', { default: null })
const category = defineModel<string | null>('category', { default: null })

const emit = defineEmits<{ change: [] }>()

const definition = ref<BudgetDefinitionDto | null>(null)
const fiscalYears = ref<FiscalYearDto[]>([])

const versionOptions = computed(() =>
  (definition.value?.versions ?? []).map((version) => ({
    label: `v${version.versionNumber} - ${version.status}${version.isCurrent ? ' (current)' : ''}`,
    value: version.id
  }))
)

const periodOptions = computed(() => {
  const year = fiscalYears.value.find((candidate) => candidate.id === definition.value?.fiscalYearId)
  if (!year) return []
  return year.periods.map((period) => ({ label: `P${period.periodNumber}`, value: period.id }))
})

function onChange() {
  emit('change')
}

onMounted(async () => {
  definition.value = await budgetsApi.getById(props.budgetDefinitionId)
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
})
</script>

<template>
  <div class="budget-analysis-filters">
    <Select
      v-model="budgetVersionId" :options="versionOptions" optionLabel="label" optionValue="value"
      placeholder="Current Version" showClear @change="onChange"
    />
    <Select
      v-model="fiscalPeriodId" :options="periodOptions" optionLabel="label" optionValue="value"
      placeholder="All Fiscal Periods" showClear @change="onChange"
    />
    <InputText v-model="departmentId" placeholder="Department Id" @change="onChange" />
    <Select v-model="category" :options="BUDGET_CATEGORIES" placeholder="All Categories" showClear @change="onChange" />
  </div>
</template>

<style scoped>
.budget-analysis-filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
  flex-wrap: wrap;
}
</style>
