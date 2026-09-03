<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { useAuthStore } from '../../../../stores/auth'
import { t } from '../../../../i18n/en'
import { customerPricesApi } from '../api'
import type { CustomerPriceDto } from '../types'

/**
 * Activate is the Rule Engine integration point: it creates/re-activates a mirrored RuleDefinition in
 * the Rule Engine module (Category "Sales.CustomerPricing") so Sales Order line pricing can later
 * evaluate whether this override wins - see ActivateCustomerPriceCommandHandler and Sales/README.md's
 * Customer Pricing section. There is no separate "apply this price" action anywhere in this UI; once
 * Active, the override is picked up automatically at Sales Order line-pricing time.
 */
const route = useRoute()
const auth = useAuthStore()
const id = route.params.id as string

const customerPrice = ref<CustomerPriceDto | null>(null)
const busy = ref(false)

async function load() {
  customerPrice.value = await customerPricesApi.getById(id)
}

async function activate() {
  busy.value = true
  try {
    await customerPricesApi.activate(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function deactivate() {
  busy.value = true
  try {
    await customerPricesApi.deactivate(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function archive() {
  busy.value = true
  try {
    await customerPricesApi.archive(id)
    await load()
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="customerPrice" class="customer-price-detail">
    <div class="customer-price-detail__header">
      <h1>{{ t('customerPricing.detailTitle') }}</h1>
      <Tag :value="customerPrice.status" />
    </div>

    <dl class="customer-price-detail__meta">
      <dt>{{ t('customerPricing.customer') }}</dt>
      <dd>{{ customerPrice.customerId }}</dd>
      <dt>{{ t('customerPricing.product') }}</dt>
      <dd>{{ customerPrice.productId }}</dd>
      <dt>{{ t('customerPricing.currency') }}</dt>
      <dd>{{ customerPrice.currencyId }}</dd>
      <dt>{{ t('customerPricing.pricingType') }}</dt>
      <dd>{{ customerPrice.pricingType }}</dd>
      <template v-if="customerPrice.pricingType === 'FixedPrice'">
        <dt>{{ t('customerPricing.unitPrice') }}</dt>
        <dd>{{ customerPrice.unitPrice }}</dd>
      </template>
      <template v-else>
        <dt>{{ t('customerPricing.discountPercentage') }}</dt>
        <dd>{{ customerPrice.discountPercentage }}%</dd>
      </template>
      <dt>{{ t('customerPricing.minQuantity') }}</dt>
      <dd>{{ customerPrice.minQuantity }}</dd>
      <dt>{{ t('customerPricing.effectiveFrom') }}</dt>
      <dd>{{ customerPrice.effectiveFrom }}</dd>
      <dt>{{ t('customerPricing.effectiveTo') }}</dt>
      <dd>{{ customerPrice.effectiveTo ?? '-' }}</dd>
      <dt>{{ t('customerPricing.priority') }}</dt>
      <dd>{{ customerPrice.priority }}</dd>
      <dt>{{ t('customerPricing.ruleDefinition') }}</dt>
      <dd>{{ customerPrice.ruleDefinitionId ?? t('customerPricing.notLinkedYet') }}</dd>
    </dl>

    <div class="customer-price-detail__actions">
      <Button
        v-if="['Draft', 'Inactive'].includes(customerPrice.status) && auth.hasPermission('Sales.CustomerPricing.Activate')"
        :label="t('customerPricing.activate')"
        severity="success"
        :loading="busy"
        @click="activate"
      />
      <Button
        v-if="customerPrice.status === 'Active' && auth.hasPermission('Sales.CustomerPricing.Deactivate')"
        :label="t('customerPricing.deactivate')"
        severity="secondary"
        :loading="busy"
        @click="deactivate"
      />
      <Button
        v-if="customerPrice.status === 'Inactive' && auth.hasPermission('Sales.CustomerPricing.Archive')"
        :label="t('customerPricing.archive')"
        severity="danger"
        text
        :loading="busy"
        @click="archive"
      />
    </div>
  </div>
</template>

<style scoped>
.customer-price-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.customer-price-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.customer-price-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
}
</style>
