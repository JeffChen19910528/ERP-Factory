<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Select from 'primevue/select'
import DatePicker from 'primevue/datepicker'
import Button from 'primevue/button'
import { t } from '../../../../i18n/en'
import { customerPricesApi } from '../api'
import type { CreateCustomerPriceRequest, CustomerPricingType } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const pricingTypeOptions: { label: string; value: CustomerPricingType }[] = [
  { label: 'Fixed Price', value: 'FixedPrice' },
  { label: 'Discount Percentage', value: 'DiscountPercentage' }
]

const form = reactive({
  customerId: '',
  productId: '',
  currencyId: '',
  pricingType: 'FixedPrice' as CustomerPricingType,
  unitPrice: 0,
  discountPercentage: 0,
  minQuantity: 0,
  effectiveFrom: new Date(),
  effectiveTo: null as Date | null,
  priority: 10
})

function toDateOnly(date: Date | null): string | null {
  if (!date) return null
  return date.toISOString().slice(0, 10)
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    const request: CreateCustomerPriceRequest = {
      customerId: form.customerId,
      productId: form.productId,
      currencyId: form.currencyId,
      pricingType: form.pricingType,
      unitPrice: form.pricingType === 'FixedPrice' ? form.unitPrice : null,
      discountPercentage: form.pricingType === 'DiscountPercentage' ? form.discountPercentage : null,
      minQuantity: form.minQuantity,
      effectiveFrom: toDateOnly(form.effectiveFrom)!,
      effectiveTo: toDateOnly(form.effectiveTo),
      priority: form.priority
    }
    const id = await customerPricesApi.create(request)
    router.push(`/sales/customer-prices/${id}`)
  } catch {
    errorMessage.value = 'Failed to create customer price. Check the fields and try again.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="customer-price-create">
    <h1>{{ t('customerPricing.newCustomerPrice') }}</h1>

    <div class="customer-price-create__field">
      <label for="customerId">{{ t('customerPricing.customer') }} Id</label>
      <InputText id="customerId" v-model="form.customerId" />
    </div>
    <div class="customer-price-create__field">
      <label for="productId">{{ t('customerPricing.product') }} Id</label>
      <InputText id="productId" v-model="form.productId" />
    </div>
    <div class="customer-price-create__field">
      <label for="currencyId">{{ t('customerPricing.currency') }} Id</label>
      <InputText id="currencyId" v-model="form.currencyId" />
    </div>
    <div class="customer-price-create__field">
      <label for="pricingType">{{ t('customerPricing.pricingType') }}</label>
      <Select id="pricingType" v-model="form.pricingType" :options="pricingTypeOptions" optionLabel="label" optionValue="value" />
    </div>
    <div v-if="form.pricingType === 'FixedPrice'" class="customer-price-create__field">
      <label for="unitPrice">{{ t('customerPricing.unitPrice') }}</label>
      <InputNumber id="unitPrice" v-model="form.unitPrice" :minFractionDigits="2" />
    </div>
    <div v-else class="customer-price-create__field">
      <label for="discountPercentage">{{ t('customerPricing.discountPercentage') }}</label>
      <InputNumber id="discountPercentage" v-model="form.discountPercentage" suffix="%" :min="0" :max="100" :minFractionDigits="2" />
    </div>
    <div class="customer-price-create__field">
      <label for="minQuantity">{{ t('customerPricing.minQuantity') }}</label>
      <InputNumber id="minQuantity" v-model="form.minQuantity" :min="0" />
    </div>
    <div class="customer-price-create__field">
      <label for="effectiveFrom">{{ t('customerPricing.effectiveFrom') }}</label>
      <DatePicker id="effectiveFrom" v-model="form.effectiveFrom" dateFormat="yy-mm-dd" />
    </div>
    <div class="customer-price-create__field">
      <label for="effectiveTo">{{ t('customerPricing.effectiveTo') }}</label>
      <DatePicker id="effectiveTo" v-model="form.effectiveTo" dateFormat="yy-mm-dd" showClear />
    </div>
    <div class="customer-price-create__field">
      <label for="priority">{{ t('customerPricing.priority') }}</label>
      <InputNumber id="priority" v-model="form.priority" :min="0" />
    </div>

    <p v-if="errorMessage" class="customer-price-create__error">{{ errorMessage }}</p>

    <div class="customer-price-create__actions">
      <Button label="Save" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.customer-price-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.customer-price-create__error {
  color: var(--p-red-500, #e24c4c);
}
.customer-price-create__actions {
  margin-top: 1rem;
}
</style>
