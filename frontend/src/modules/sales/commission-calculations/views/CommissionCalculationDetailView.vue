<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import InputText from 'primevue/inputtext'
import { useAuthStore } from '../../../../stores/auth'
import { t } from '../../../../i18n/en'
import { commissionCalculationsApi } from '../api'
import type { CommissionCalculationDto } from '../types'

/**
 * There is deliberately no Create action here - a CommissionCalculation is only ever created
 * automatically when its source Sales Order reaches Closed (see SalesOrderClosedCommissionHandler).
 * Approve/Reject/Settle/Void are direct, permission-gated status changes (no Workflow-module approval
 * chain) - see CommissionCalculation.Approve's own doc comment for why.
 */
const route = useRoute()
const auth = useAuthStore()
const id = route.params.id as string

const calculation = ref<CommissionCalculationDto | null>(null)
const busy = ref(false)
const rejectReason = ref('')
const voidReason = ref('')

async function load() {
  calculation.value = await commissionCalculationsApi.getById(id)
}

async function approve() {
  busy.value = true
  try {
    await commissionCalculationsApi.approve(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function reject() {
  busy.value = true
  try {
    await commissionCalculationsApi.reject(id, rejectReason.value)
    await load()
  } finally {
    busy.value = false
  }
}

async function settle() {
  busy.value = true
  try {
    await commissionCalculationsApi.settle(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function voidCalculation() {
  busy.value = true
  try {
    await commissionCalculationsApi.void(id, voidReason.value)
    await load()
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="calculation" class="commission-calculation-detail">
    <div class="commission-calculation-detail__header">
      <h1>{{ t('commissionCalculation.detailTitle') }}</h1>
      <Tag :value="calculation.status" />
    </div>

    <dl class="commission-calculation-detail__meta">
      <dt>{{ t('commissionCalculation.salesOrderId') }}</dt>
      <dd>{{ calculation.salesOrderId }}</dd>
      <dt>{{ t('commissionCalculation.salespersonId') }}</dt>
      <dd>{{ calculation.salespersonId }}</dd>
      <dt>{{ t('commissionCalculation.commissionPlanId') }}</dt>
      <dd>{{ calculation.commissionPlanId }}</dd>
      <dt>{{ t('commissionCalculation.orderTotal') }}</dt>
      <dd>{{ calculation.orderTotal }}</dd>
      <dt>{{ t('commissionCalculation.computedAmount') }}</dt>
      <dd>{{ calculation.computedAmount }}</dd>
      <template v-if="calculation.rejectionReason">
        <dt>{{ t('commissionCalculation.rejectionReason') }}</dt>
        <dd>{{ calculation.rejectionReason }}</dd>
      </template>
      <template v-if="calculation.voidReason">
        <dt>{{ t('commissionCalculation.voidReason') }}</dt>
        <dd>{{ calculation.voidReason }}</dd>
      </template>
    </dl>

    <div v-if="calculation.status === 'Pending'" class="commission-calculation-detail__reason">
      <InputText v-model="rejectReason" :placeholder="t('commissionCalculation.rejectionReasonPlaceholder')" />
    </div>
    <div v-if="['Pending', 'Approved'].includes(calculation.status)" class="commission-calculation-detail__reason">
      <InputText v-model="voidReason" :placeholder="t('commissionCalculation.voidReasonPlaceholder')" />
    </div>

    <div class="commission-calculation-detail__actions">
      <Button
        v-if="calculation.status === 'Pending' && auth.hasPermission('Sales.CommissionCalculation.Approve')"
        :label="t('commissionCalculation.approve')"
        severity="success"
        :loading="busy"
        @click="approve"
      />
      <Button
        v-if="calculation.status === 'Pending' && auth.hasPermission('Sales.CommissionCalculation.Reject')"
        :label="t('commissionCalculation.reject')"
        severity="danger"
        :loading="busy"
        :disabled="!rejectReason"
        @click="reject"
      />
      <Button
        v-if="calculation.status === 'Approved' && auth.hasPermission('Sales.CommissionCalculation.Settle')"
        :label="t('commissionCalculation.settle')"
        severity="info"
        :loading="busy"
        @click="settle"
      />
      <Button
        v-if="['Pending', 'Approved'].includes(calculation.status) && auth.hasPermission('Sales.CommissionCalculation.Void')"
        :label="t('commissionCalculation.void')"
        severity="secondary"
        text
        :loading="busy"
        :disabled="!voidReason"
        @click="voidCalculation"
      />
    </div>
  </div>
</template>

<style scoped>
.commission-calculation-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.commission-calculation-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.commission-calculation-detail__reason {
  margin-bottom: 0.5rem;
  max-width: 24rem;
}
.commission-calculation-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
}
</style>
