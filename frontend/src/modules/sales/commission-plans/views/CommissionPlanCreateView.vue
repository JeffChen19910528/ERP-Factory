<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import DatePicker from 'primevue/datepicker'
import Button from 'primevue/button'
import { t } from '../../../../i18n/en'
import { commissionPlansApi } from '../api'
import type { CommissionRateTierDto, CreateCommissionPlanRequest } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const form = reactive({
  code: '',
  name: '',
  salespersonId: '',
  salespersonCategory: '',
  effectiveFrom: new Date(),
  effectiveTo: null as Date | null,
  priority: 10
})

/** Tiered rate breakpoints - e.g. "0 to 10,000 at 2%, 10,000+ at 3%". The last row's "To" is left
 * empty to mean open-ended, matching CommissionRateTier's own ToAmount=null convention. */
const tiers = ref<{ fromAmount: number; toAmount: number | null; ratePercentage: number }[]>([
  { fromAmount: 0, toAmount: null, ratePercentage: 2 }
])

function addTier() {
  const last = tiers.value[tiers.value.length - 1]
  tiers.value.push({ fromAmount: last?.toAmount ?? 0, toAmount: null, ratePercentage: 3 })
}

function removeTier(index: number) {
  tiers.value.splice(index, 1)
}

function toDateOnly(date: Date | null): string | null {
  if (!date) return null
  return date.toISOString().slice(0, 10)
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    const request: CreateCommissionPlanRequest = {
      code: form.code,
      name: form.name,
      salespersonId: form.salespersonId || null,
      salespersonCategory: form.salespersonCategory || null,
      effectiveFrom: toDateOnly(form.effectiveFrom)!,
      effectiveTo: toDateOnly(form.effectiveTo),
      priority: form.priority,
      tiers: tiers.value as CommissionRateTierDto[]
    }
    const id = await commissionPlansApi.create(request)
    router.push(`/sales/commission-plans/${id}`)
  } catch {
    errorMessage.value = 'Failed to create commission plan. Check the fields and try again.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="commission-plan-create">
    <h1>{{ t('commissionPlan.newPlan') }}</h1>

    <div class="commission-plan-create__field">
      <label for="code">{{ t('commissionPlan.code') }}</label>
      <InputText id="code" v-model="form.code" />
    </div>
    <div class="commission-plan-create__field">
      <label for="name">{{ t('commissionPlan.name') }}</label>
      <InputText id="name" v-model="form.name" />
    </div>
    <div class="commission-plan-create__field">
      <label for="salespersonId">{{ t('commissionPlan.salespersonId') }}</label>
      <InputText id="salespersonId" v-model="form.salespersonId" placeholder="Guid (optional)" />
    </div>
    <div class="commission-plan-create__field">
      <label for="salespersonCategory">{{ t('commissionPlan.salespersonCategory') }}</label>
      <InputText id="salespersonCategory" v-model="form.salespersonCategory" />
    </div>
    <div class="commission-plan-create__field">
      <label for="effectiveFrom">{{ t('commissionPlan.effectiveFrom') }}</label>
      <DatePicker id="effectiveFrom" v-model="form.effectiveFrom" dateFormat="yy-mm-dd" />
    </div>
    <div class="commission-plan-create__field">
      <label for="effectiveTo">{{ t('commissionPlan.effectiveTo') }}</label>
      <DatePicker id="effectiveTo" v-model="form.effectiveTo" dateFormat="yy-mm-dd" showClear />
    </div>
    <div class="commission-plan-create__field">
      <label for="priority">{{ t('commissionPlan.priority') }}</label>
      <InputNumber id="priority" v-model="form.priority" :min="0" />
    </div>

    <h2>{{ t('commissionPlan.tiers') }}</h2>
    <div v-for="(tier, index) in tiers" :key="index" class="commission-plan-create__tier">
      <InputNumber v-model="tier.fromAmount" :placeholder="t('commissionPlan.fromAmount')" :minFractionDigits="2" />
      <InputNumber v-model="tier.toAmount" :placeholder="t('commissionPlan.toAmountOpenEnded')" :minFractionDigits="2" showClear />
      <InputNumber v-model="tier.ratePercentage" suffix="%" :min="0" :max="100" :minFractionDigits="2" />
      <Button icon="pi pi-trash" severity="danger" text @click="removeTier(index)" />
    </div>
    <Button :label="t('commissionPlan.addTier')" icon="pi pi-plus" text @click="addTier" />

    <p v-if="errorMessage" class="commission-plan-create__error">{{ errorMessage }}</p>

    <div class="commission-plan-create__actions">
      <Button label="Save" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.commission-plan-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.commission-plan-create__tier {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  margin-bottom: 0.5rem;
}
.commission-plan-create__error {
  color: var(--p-red-500, #e24c4c);
}
.commission-plan-create__actions {
  margin-top: 1rem;
}
</style>
