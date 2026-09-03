<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Select from 'primevue/select'
import MultiSelect from 'primevue/multiselect'
import DatePicker from 'primevue/datepicker'
import { depreciationRunsApi } from '../api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import { assetCategoriesApi } from '../../asset-categories/api'
import { fixedAssetsApi } from '../../fixed-assets/api'
import { useAuthStore } from '../../../../stores/auth'
import { DEPRECIATION_RUN_SCOPE_TYPES, type DepreciationRunPreviewDto, type DepreciationRunScopeType } from '../types'
import type { FiscalYearDto } from '../../fiscal-years/types'
import type { AssetCategoryDto } from '../../asset-categories/types'
import type { FixedAssetDto } from '../../fixed-assets/types'

const router = useRouter()
const auth = useAuthStore()

const fiscalYears = ref<FiscalYearDto[]>([])
const categories = ref<AssetCategoryDto[]>([])
const fixedAssets = ref<FixedAssetDto[]>([])

const preview = ref<DepreciationRunPreviewDto | null>(null)
const previewing = ref(false)
const creating = ref(false)
const errorMessage = ref<string | null>(null)

function todayIso(): string {
  return new Date().toISOString().slice(0, 10)
}

function toIsoDate(date: Date | null): string {
  return date ? date.toISOString().slice(0, 10) : todayIso()
}

const form = reactive({
  fiscalPeriodId: '',
  runDateInput: new Date(),
  scopeType: 'AllEligibleAssets' as DepreciationRunScopeType,
  scopeAssetCategoryId: '',
  scopeAssetIds: [] as string[]
})

const periodOptions = computed(() =>
  fiscalYears.value.flatMap((year) =>
    year.periods
      .filter((p) => p.status === 'Open')
      .map((p) => ({ label: `${year.code} - P${p.periodNumber} (${p.startDate} to ${p.endDate})`, value: p.id }))
  )
)

const categoryOptions = computed(() => categories.value.map((c) => ({ label: `${c.categoryCode} - ${c.categoryName}`, value: c.id })))

const fixedAssetOptions = computed(() => fixedAssets.value.map((a) => ({ label: `${a.assetNumber} - ${a.assetName}`, value: a.id })))

async function loadFiscalYears() {
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
}

async function loadCategories() {
  const result = await assetCategoriesApi.search(1, 500, { status: 'Active' })
  categories.value = result.items
}

async function loadFixedAssets() {
  const result = await fixedAssetsApi.search(1, 500, { status: 'InService' })
  fixedAssets.value = result.items
}

function buildRequest() {
  return {
    fiscalPeriodId: form.fiscalPeriodId,
    runDate: toIsoDate(form.runDateInput),
    scopeType: form.scopeType,
    scopeAssetCategoryId: form.scopeType === 'AssetCategory' ? form.scopeAssetCategoryId || null : null,
    scopeAssetIds: form.scopeType === 'ExplicitAssets' ? form.scopeAssetIds : null
  }
}

async function runPreview() {
  previewing.value = true
  errorMessage.value = null
  preview.value = null
  try {
    preview.value = await depreciationRunsApi.preview(buildRequest())
  } catch {
    errorMessage.value = 'Failed to Preview Depreciation Run. Check that the Fiscal Period is Open and the Scope is valid.'
  } finally {
    previewing.value = false
  }
}

async function createRun() {
  creating.value = true
  errorMessage.value = null
  try {
    const id = await depreciationRunsApi.create(buildRequest())
    router.push({ name: 'finance-depreciation-run-detail', params: { id } })
  } catch {
    errorMessage.value = 'Failed to create Depreciation Run from this Preview.'
  } finally {
    creating.value = false
  }
}

function outcomeSeverity(outcome: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
  switch (outcome) {
    case 'Posted':
      return 'success'
    case 'Eligible':
      return 'info'
    case 'Skipped':
      return 'warn'
    case 'Failed':
      return 'danger'
    default:
      return 'secondary'
  }
}

onMounted(() => {
  loadFiscalYears()
  loadCategories()
  loadFixedAssets()
})
</script>

<template>
  <div class="depreciation-run-preview">
    <h1>Preview Depreciation Run</h1>
    <p class="depreciation-run-preview__hint">
      A Preview is a dry run with zero side effects - nothing is persisted until "Create Run" turns it into a
      Draft Depreciation Run. Every eligible Fixed Asset's next Period is computed and shown as Eligible,
      Skipped (with reason), or Failed (with reason).
    </p>

    <p v-if="errorMessage" class="depreciation-run-preview__error">{{ errorMessage }}</p>

    <div class="depreciation-run-preview__field">
      <label for="fiscalPeriodId">Fiscal Period</label>
      <Select
        id="fiscalPeriodId" v-model="form.fiscalPeriodId" :options="periodOptions" optionLabel="label" optionValue="value"
        filter placeholder="Select an Open Fiscal Period"
      />
    </div>

    <div class="depreciation-run-preview__field">
      <label for="runDate">Run Date</label>
      <DatePicker id="runDate" v-model="form.runDateInput" showIcon />
    </div>

    <div class="depreciation-run-preview__field">
      <label for="scopeType">Scope</label>
      <Select id="scopeType" v-model="form.scopeType" :options="DEPRECIATION_RUN_SCOPE_TYPES" />
    </div>

    <div v-if="form.scopeType === 'AssetCategory'" class="depreciation-run-preview__field">
      <label for="scopeAssetCategoryId">Asset Category</label>
      <Select
        id="scopeAssetCategoryId" v-model="form.scopeAssetCategoryId" :options="categoryOptions" optionLabel="label"
        optionValue="value" filter placeholder="Select an Asset Category"
      />
    </div>

    <div v-if="form.scopeType === 'ExplicitAssets'" class="depreciation-run-preview__field">
      <label for="scopeAssetIds">Fixed Assets</label>
      <MultiSelect
        id="scopeAssetIds" v-model="form.scopeAssetIds" :options="fixedAssetOptions" optionLabel="label" optionValue="value"
        filter placeholder="Select In Service Fixed Assets" display="chip"
      />
    </div>

    <div class="depreciation-run-preview__actions">
      <Button label="Preview" :loading="previewing" @click="runPreview" />
      <Button
        v-if="preview && auth.hasPermission('Finance.DepreciationRun.Create')"
        label="Create Run"
        severity="success"
        :loading="creating"
        @click="createRun"
      />
    </div>

    <template v-if="preview">
      <h2>Preview Result</h2>
      <DataTable :value="preview.lines" dataKey="fixedAssetId">
        <Column header="Fixed Asset">
          <template #body="{ data }">
            <router-link :to="`/finance/fixed-assets/${data.fixedAssetId}`">{{ data.fixedAssetId }}</router-link>
          </template>
        </Column>
        <Column header="Depreciation Schedule">
          <template #body="{ data }">
            <router-link :to="`/finance/depreciation-schedules/${data.depreciationScheduleId}`">
              {{ data.depreciationScheduleId }}
            </router-link>
          </template>
        </Column>
        <Column field="depreciationAmount" header="Amount" />
        <Column header="Outcome">
          <template #body="{ data }">
            <Tag :value="data.outcome" :severity="outcomeSeverity(data.outcome)" />
          </template>
        </Column>
        <Column header="Reason">
          <template #body="{ data }">{{ data.skipReason ?? data.failureReason ?? '-' }}</template>
        </Column>
      </DataTable>
    </template>
  </div>
</template>

<style scoped>
.depreciation-run-preview {
  max-width: 48rem;
}
.depreciation-run-preview__hint {
  color: var(--p-text-muted-color, #6b7280);
  margin-bottom: 1rem;
}
.depreciation-run-preview__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.depreciation-run-preview__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.depreciation-run-preview__actions {
  display: flex;
  gap: 0.5rem;
  margin: 1rem 0;
}
</style>
