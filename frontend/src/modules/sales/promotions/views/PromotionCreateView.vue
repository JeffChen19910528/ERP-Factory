<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Select from 'primevue/select'
import DatePicker from 'primevue/datepicker'
import Button from 'primevue/button'
import { t } from '../../../../i18n/en'
import { promotionsApi } from '../api'
import type { CreatePromotionRequest, PromotionType } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const promotionTypeOptions: { label: string; value: PromotionType }[] = [
  { label: 'Percentage', value: 'Percentage' },
  { label: 'Fixed Amount', value: 'FixedAmount' },
  { label: 'Buy X Get Y', value: 'BuyXGetY' }
]

const form = reactive({
  code: '',
  name: '',
  promotionType: 'Percentage' as PromotionType,
  discountValue: 0,
  buyQuantity: 3,
  getQuantity: 1,
  effectiveFrom: new Date(),
  effectiveTo: null as Date | null,
  priority: 10,
  customerCategory: '',
  productCategory: ''
})

function toDateOnly(date: Date | null): string | null {
  if (!date) return null
  return date.toISOString().slice(0, 10)
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    const request: CreatePromotionRequest = {
      code: form.code,
      name: form.name,
      promotionType: form.promotionType,
      discountValue: form.promotionType === 'BuyXGetY' ? null : form.discountValue,
      buyQuantity: form.promotionType === 'BuyXGetY' ? form.buyQuantity : null,
      getQuantity: form.promotionType === 'BuyXGetY' ? form.getQuantity : null,
      effectiveFrom: toDateOnly(form.effectiveFrom)!,
      effectiveTo: toDateOnly(form.effectiveTo),
      priority: form.priority,
      customerIds: null,
      customerCategory: form.customerCategory || null,
      productIds: null,
      productCategory: form.productCategory || null
    }
    const id = await promotionsApi.create(request)
    router.push(`/sales/promotions/${id}`)
  } catch {
    errorMessage.value = 'Failed to create promotion. Check the fields and try again.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="promotion-create">
    <h1>{{ t('promotion.newPromotion') }}</h1>

    <div class="promotion-create__field">
      <label for="code">{{ t('promotion.code') }}</label>
      <InputText id="code" v-model="form.code" />
    </div>
    <div class="promotion-create__field">
      <label for="name">{{ t('promotion.name') }}</label>
      <InputText id="name" v-model="form.name" />
    </div>
    <div class="promotion-create__field">
      <label for="promotionType">{{ t('promotion.promotionType') }}</label>
      <Select id="promotionType" v-model="form.promotionType" :options="promotionTypeOptions" optionLabel="label" optionValue="value" />
    </div>
    <div v-if="form.promotionType === 'Percentage'" class="promotion-create__field">
      <label for="discountValue">{{ t('promotion.discountPercentage') }}</label>
      <InputNumber id="discountValue" v-model="form.discountValue" suffix="%" :min="0" :max="100" :minFractionDigits="2" />
    </div>
    <div v-else-if="form.promotionType === 'FixedAmount'" class="promotion-create__field">
      <label for="discountValue">{{ t('promotion.discountAmount') }}</label>
      <InputNumber id="discountValue" v-model="form.discountValue" :min="0" :minFractionDigits="2" />
    </div>
    <template v-else>
      <div class="promotion-create__field">
        <label for="buyQuantity">{{ t('promotion.buyQuantity') }}</label>
        <InputNumber id="buyQuantity" v-model="form.buyQuantity" :min="1" />
      </div>
      <div class="promotion-create__field">
        <label for="getQuantity">{{ t('promotion.getQuantity') }}</label>
        <InputNumber id="getQuantity" v-model="form.getQuantity" :min="1" />
      </div>
    </template>
    <div class="promotion-create__field">
      <label for="customerCategory">{{ t('promotion.customerCategory') }}</label>
      <InputText id="customerCategory" v-model="form.customerCategory" />
    </div>
    <div class="promotion-create__field">
      <label for="productCategory">{{ t('promotion.productCategory') }}</label>
      <InputText id="productCategory" v-model="form.productCategory" />
    </div>
    <div class="promotion-create__field">
      <label for="effectiveFrom">{{ t('promotion.effectiveFrom') }}</label>
      <DatePicker id="effectiveFrom" v-model="form.effectiveFrom" dateFormat="yy-mm-dd" />
    </div>
    <div class="promotion-create__field">
      <label for="effectiveTo">{{ t('promotion.effectiveTo') }}</label>
      <DatePicker id="effectiveTo" v-model="form.effectiveTo" dateFormat="yy-mm-dd" showClear />
    </div>
    <div class="promotion-create__field">
      <label for="priority">{{ t('promotion.priority') }}</label>
      <InputNumber id="priority" v-model="form.priority" :min="0" />
    </div>

    <p v-if="errorMessage" class="promotion-create__error">{{ errorMessage }}</p>

    <div class="promotion-create__actions">
      <Button label="Save" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.promotion-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.promotion-create__error {
  color: var(--p-red-500, #e24c4c);
}
.promotion-create__actions {
  margin-top: 1rem;
}
</style>
