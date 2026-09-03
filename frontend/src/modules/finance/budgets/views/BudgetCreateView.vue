<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import Button from 'primevue/button'
import { budgetsApi } from '../api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import { BUDGET_SCENARIOS, type BudgetScenario, type CreateBudgetDefinitionRequest } from '../types'
import type { FiscalYearDto } from '../../fiscal-years/types'

const router = useRouter()

const fiscalYears = ref<FiscalYearDto[]>([])
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const form = reactive({
  name: '',
  fiscalYearId: '',
  scenario: 'Baseline' as BudgetScenario,
  description: ''
})

/** Create requires an existing, Open Fiscal Year in the caller's own Company (Business Rule 5) - the
 * picker offers Open Fiscal Years only, and the backend re-checks (FISCAL_YEAR_NOT_FOUND). */
const fiscalYearOptions = computed(() =>
  fiscalYears.value
    .filter((year) => year.status === 'Open')
    .map((year) => ({ label: `${year.code} (${year.startDate} to ${year.endDate})`, value: year.id }))
)

async function loadFiscalYears() {
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    const request: CreateBudgetDefinitionRequest = {
      name: form.name,
      fiscalYearId: form.fiscalYearId,
      scenario: form.scenario,
      description: form.description || null
    }
    const id = await budgetsApi.create(request)
    router.push({ name: 'finance-budget-detail', params: { id } })
  } catch {
    errorMessage.value =
      'Failed to create Budget Definition. The Fiscal Year must exist, be Open, and belong to your own Company.'
  } finally {
    saving.value = false
  }
}

onMounted(loadFiscalYears)
</script>

<template>
  <div class="budget-create">
    <h1>New Budget</h1>
    <p class="budget-create__hint">
      A Budget Definition is created as Version 1, Draft, with zero Lines. Lines are added afterwards on the
      Budget's own detail page, then the Budget is submitted for approval through the Workflow module.
    </p>

    <p v-if="errorMessage" class="budget-create__error">{{ errorMessage }}</p>

    <div class="budget-create__field">
      <label for="name">Name</label>
      <InputText id="name" v-model="form.name" />
    </div>
    <div class="budget-create__field">
      <label for="fiscalYearId">Fiscal Year</label>
      <Select
        id="fiscalYearId" v-model="form.fiscalYearId" :options="fiscalYearOptions" optionLabel="label"
        optionValue="value" filter placeholder="Select an Open Fiscal Year"
      />
    </div>
    <div class="budget-create__field">
      <label for="scenario">Scenario</label>
      <Select id="scenario" v-model="form.scenario" :options="BUDGET_SCENARIOS" />
    </div>
    <div class="budget-create__field">
      <label for="description">Description (optional)</label>
      <InputText id="description" v-model="form.description" />
    </div>

    <div class="budget-create__actions">
      <Button label="Cancel" text @click="router.push({ name: 'finance-budgets' })" />
      <Button label="Save" :loading="saving" :disabled="!form.name || !form.fiscalYearId" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.budget-create__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.budget-create__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.budget-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 32rem;
}
.budget-create__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
}
</style>
