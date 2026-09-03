<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import Button from 'primevue/button'
import InputNumber from 'primevue/inputnumber'
import Select from 'primevue/select'
import DatePicker from 'primevue/datepicker'
import { depreciationReferenceApi, depreciationSchedulesApi } from '../api'
import { fixedAssetsApi } from '../../fixed-assets/api'
import { DEPRECIATION_FREQUENCIES, type CreateDepreciationScheduleRequest, type DepreciationMethod, type DepreciationMethodMetadataDto } from '../types'
import type { FixedAssetDto } from '../../fixed-assets/types'

const route = useRoute()
const router = useRouter()

const fixedAssetId = ref((route.query.fixedAssetId as string) ?? '')
const fixedAsset = ref<FixedAssetDto | null>(null)
const methods = ref<DepreciationMethodMetadataDto[]>([])
const saving = ref(false)
const errorMessage = ref<string | null>(null)

function todayIso(): string {
  return new Date().toISOString().slice(0, 10)
}

function toIsoDate(date: Date | null): string {
  return date ? date.toISOString().slice(0, 10) : todayIso()
}

const form = reactive({
  method: 'StraightLine' as DepreciationMethod,
  residualValue: null as number | null,
  usefulLifeMonths: null as number | null,
  depreciationRate: null as number | null,
  totalProductionUnits: null as number | null,
  depreciationStartDateInput: new Date(),
  frequency: 'Monthly' as (typeof DEPRECIATION_FREQUENCIES)[number]
})

const methodOptions = computed(() => methods.value.map((m) => ({ label: m.displayName, value: m.method })))

const selectedMethodMetadata = computed<DepreciationMethodMetadataDto | undefined>(() =>
  methods.value.find((m) => m.method === form.method)
)

const showUsefulLifeMonths = computed(() => selectedMethodMetadata.value?.requiresUsefulLifeMonths ?? true)
const showDepreciationRate = computed(() => selectedMethodMetadata.value?.requiresDepreciationRate ?? false)
const showTotalProductionUnits = computed(() => selectedMethodMetadata.value?.requiresTotalProductionUnits ?? false)

async function loadFixedAsset() {
  if (!fixedAssetId.value) return
  fixedAsset.value = await fixedAssetsApi.getById(fixedAssetId.value)
}

async function loadMethods() {
  methods.value = await depreciationReferenceApi.getMethods()
}

async function save() {
  if (!fixedAssetId.value) {
    errorMessage.value = 'A Fixed Asset must be selected.'
    return
  }
  saving.value = true
  errorMessage.value = null
  try {
    const request: CreateDepreciationScheduleRequest = {
      fixedAssetId: fixedAssetId.value,
      method: form.method,
      residualValue: form.residualValue ?? 0,
      usefulLifeMonths: showUsefulLifeMonths.value ? form.usefulLifeMonths : null,
      depreciationRate: showDepreciationRate.value ? form.depreciationRate : null,
      totalProductionUnits: showTotalProductionUnits.value ? form.totalProductionUnits : null,
      depreciationStartDate: toIsoDate(form.depreciationStartDateInput),
      frequency: form.frequency
    }
    const id = await depreciationSchedulesApi.create(request)
    router.push({ name: 'finance-depreciation-schedule-detail', params: { id } })
  } catch {
    errorMessage.value =
      'Failed to create Depreciation Schedule. The Fixed Asset must be In Service and must not already have an Active Schedule.'
  } finally {
    saving.value = false
  }
}

onMounted(() => {
  loadFixedAsset()
  loadMethods()
})
</script>

<template>
  <div class="depreciation-schedule-create">
    <h1>New Depreciation Schedule</h1>
    <p class="depreciation-schedule-create__hint">
      A Depreciation Schedule can only be created for an In Service Fixed Asset that does not already have an
      Active Schedule. Which fields are required depends on the selected Method.
    </p>

    <div v-if="fixedAsset" class="depreciation-schedule-create__asset">
      For Fixed Asset <strong>{{ fixedAsset.assetNumber }} - {{ fixedAsset.assetName }}</strong>
      (Capitalized Cost {{ fixedAsset.capitalizedCost }})
    </div>
    <div v-else class="depreciation-schedule-create__field">
      <label for="fixedAssetId">Fixed Asset Id</label>
      <input id="fixedAssetId" v-model="fixedAssetId" class="depreciation-schedule-create__text-input" @change="loadFixedAsset" />
    </div>

    <p v-if="errorMessage" class="depreciation-schedule-create__error">{{ errorMessage }}</p>

    <div class="depreciation-schedule-create__field">
      <label for="method">Method</label>
      <Select id="method" v-model="form.method" :options="methodOptions" optionLabel="label" optionValue="value" />
      <small v-if="selectedMethodMetadata">{{ selectedMethodMetadata.description }}</small>
    </div>

    <div class="depreciation-schedule-create__field">
      <label for="residualValue">Residual Value</label>
      <InputNumber id="residualValue" v-model="form.residualValue" mode="decimal" :minFractionDigits="2" />
    </div>

    <div v-if="showUsefulLifeMonths" class="depreciation-schedule-create__field">
      <label for="usefulLifeMonths">Useful Life (Months)</label>
      <InputNumber id="usefulLifeMonths" v-model="form.usefulLifeMonths" :min="1" />
    </div>

    <div v-if="showDepreciationRate" class="depreciation-schedule-create__field">
      <label for="depreciationRate">Depreciation Rate (%)</label>
      <InputNumber id="depreciationRate" v-model="form.depreciationRate" mode="decimal" :minFractionDigits="2" suffix="%" />
    </div>

    <div v-if="showTotalProductionUnits" class="depreciation-schedule-create__field">
      <label for="totalProductionUnits">Total Production Units</label>
      <InputNumber id="totalProductionUnits" v-model="form.totalProductionUnits" mode="decimal" />
    </div>

    <div class="depreciation-schedule-create__field">
      <label for="depreciationStartDate">Depreciation Start Date</label>
      <DatePicker id="depreciationStartDate" v-model="form.depreciationStartDateInput" showIcon />
    </div>

    <div class="depreciation-schedule-create__field">
      <label for="frequency">Frequency</label>
      <Select id="frequency" v-model="form.frequency" :options="DEPRECIATION_FREQUENCIES" />
    </div>

    <div class="depreciation-schedule-create__actions">
      <Button label="Cancel" text @click="router.back()" />
      <Button label="Create Schedule" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.depreciation-schedule-create {
  max-width: 32rem;
}
.depreciation-schedule-create__hint {
  color: var(--p-text-muted-color, #6b7280);
  margin-bottom: 1rem;
}
.depreciation-schedule-create__asset {
  margin-bottom: 1rem;
}
.depreciation-schedule-create__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.depreciation-schedule-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.depreciation-schedule-create__text-input {
  padding: 0.5rem;
  border: 1px solid var(--p-surface-border, #ddd);
  border-radius: 6px;
}
.depreciation-schedule-create__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
}
</style>
