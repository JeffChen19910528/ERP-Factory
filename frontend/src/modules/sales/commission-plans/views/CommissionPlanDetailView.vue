<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { useAuthStore } from '../../../../stores/auth'
import { t } from '../../../../i18n/en'
import { commissionPlansApi } from '../api'
import type { CommissionPlanDto } from '../types'

/**
 * Activate is the Rule Engine integration point: it creates/versions/re-activates a mirrored
 * RuleDefinition (Category "Sales.Commission") with one RuleAction per rate tier - see
 * ActivateCommissionPlanCommandHandler and Sales/README.md's Commission section.
 */
const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const id = route.params.id as string

const plan = ref<CommissionPlanDto | null>(null)
const busy = ref(false)

async function load() {
  plan.value = await commissionPlansApi.getById(id)
}

async function activate() {
  busy.value = true
  try {
    await commissionPlansApi.activate(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function deactivate() {
  busy.value = true
  try {
    await commissionPlansApi.deactivate(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function expire() {
  busy.value = true
  try {
    await commissionPlansApi.expire(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function archive() {
  busy.value = true
  try {
    await commissionPlansApi.archive(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function createNewVersion() {
  busy.value = true
  try {
    const newVersionId = await commissionPlansApi.createNewVersion(id)
    router.push(`/sales/commission-plans/${newVersionId}`)
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="plan" class="commission-plan-detail">
    <div class="commission-plan-detail__header">
      <h1>{{ t('commissionPlan.detailTitle') }}</h1>
      <Tag :value="plan.status" />
      <Tag :value="`v${plan.version}`" severity="info" />
    </div>

    <dl class="commission-plan-detail__meta">
      <dt>{{ t('commissionPlan.code') }}</dt>
      <dd>{{ plan.code }}</dd>
      <dt>{{ t('commissionPlan.name') }}</dt>
      <dd>{{ plan.name }}</dd>
      <dt>{{ t('commissionPlan.salespersonId') }}</dt>
      <dd>{{ plan.salespersonId ?? '-' }}</dd>
      <dt>{{ t('commissionPlan.salespersonCategory') }}</dt>
      <dd>{{ plan.salespersonCategory ?? '-' }}</dd>
      <dt>{{ t('commissionPlan.effectiveFrom') }}</dt>
      <dd>{{ plan.effectiveFrom }}</dd>
      <dt>{{ t('commissionPlan.effectiveTo') }}</dt>
      <dd>{{ plan.effectiveTo ?? '-' }}</dd>
      <dt>{{ t('commissionPlan.priority') }}</dt>
      <dd>{{ plan.priority }}</dd>
      <dt>{{ t('commissionPlan.ruleDefinition') }}</dt>
      <dd>{{ plan.ruleDefinitionId ?? t('commissionPlan.notLinkedYet') }}</dd>
    </dl>

    <h2>{{ t('commissionPlan.tiers') }}</h2>
    <table class="commission-plan-detail__tiers">
      <thead>
        <tr>
          <th>{{ t('commissionPlan.fromAmount') }}</th>
          <th>{{ t('commissionPlan.toAmountOpenEnded') }}</th>
          <th>{{ t('commissionPlan.ratePercentage') }}</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="(tier, index) in plan.tiers" :key="index">
          <td>{{ tier.fromAmount }}</td>
          <td>{{ tier.toAmount ?? '∞' }}</td>
          <td>{{ tier.ratePercentage }}%</td>
        </tr>
      </tbody>
    </table>

    <div class="commission-plan-detail__actions">
      <Button
        v-if="['Draft', 'Inactive'].includes(plan.status) && auth.hasPermission('Sales.CommissionPlan.Activate')"
        :label="t('commissionPlan.activate')"
        severity="success"
        :loading="busy"
        @click="activate"
      />
      <Button
        v-if="plan.status === 'Active' && auth.hasPermission('Sales.CommissionPlan.Deactivate')"
        :label="t('commissionPlan.deactivate')"
        severity="secondary"
        :loading="busy"
        @click="deactivate"
      />
      <Button
        v-if="['Active', 'Inactive'].includes(plan.status) && auth.hasPermission('Sales.CommissionPlan.Deactivate')"
        :label="t('commissionPlan.expire')"
        severity="warn"
        :loading="busy"
        @click="expire"
      />
      <Button
        v-if="['Inactive', 'Expired'].includes(plan.status) && auth.hasPermission('Sales.CommissionPlan.Archive')"
        :label="t('commissionPlan.archive')"
        severity="danger"
        text
        :loading="busy"
        @click="archive"
      />
      <Button
        v-if="['Active', 'Inactive'].includes(plan.status) && auth.hasPermission('Sales.CommissionPlan.Create')"
        :label="t('commissionPlan.newVersion')"
        severity="info"
        outlined
        :loading="busy"
        @click="createNewVersion"
      />
    </div>
  </div>
</template>

<style scoped>
.commission-plan-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.commission-plan-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.commission-plan-detail__tiers {
  border-collapse: collapse;
  margin-bottom: 1rem;
}
.commission-plan-detail__tiers th,
.commission-plan-detail__tiers td {
  border: 1px solid var(--p-surface-300, #ccc);
  padding: 0.25rem 0.75rem;
  text-align: left;
}
.commission-plan-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
}
</style>
