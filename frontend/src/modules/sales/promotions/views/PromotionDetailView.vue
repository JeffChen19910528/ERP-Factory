<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { useAuthStore } from '../../../../stores/auth'
import { t } from '../../../../i18n/en'
import { promotionsApi } from '../api'
import type { PromotionDto } from '../types'

/**
 * Activate is the Rule Engine integration point: it creates/versions/re-activates a mirrored
 * RuleDefinition in the Rule Engine module (Category "Sales.Promotion") so Sales Order line pricing can
 * later evaluate whether this promotion wins - see ActivatePromotionCommandHandler and
 * Sales/README.md's Promotion section. "New Version" is how an Active/Inactive Promotion gets edited:
 * it produces a Draft copy (Version + 1) that can then be Updated and Activated on its own, reusing Rule
 * Engine's own versioning rather than a second mechanism in Sales.
 */
const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const id = route.params.id as string

const promotion = ref<PromotionDto | null>(null)
const busy = ref(false)

async function load() {
  promotion.value = await promotionsApi.getById(id)
}

async function activate() {
  busy.value = true
  try {
    await promotionsApi.activate(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function deactivate() {
  busy.value = true
  try {
    await promotionsApi.deactivate(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function expire() {
  busy.value = true
  try {
    await promotionsApi.expire(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function archive() {
  busy.value = true
  try {
    await promotionsApi.archive(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function createNewVersion() {
  busy.value = true
  try {
    const newVersionId = await promotionsApi.createNewVersion(id)
    router.push(`/sales/promotions/${newVersionId}`)
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="promotion" class="promotion-detail">
    <div class="promotion-detail__header">
      <h1>{{ t('promotion.detailTitle') }}</h1>
      <Tag :value="promotion.status" />
      <Tag :value="`v${promotion.version}`" severity="info" />
    </div>

    <dl class="promotion-detail__meta">
      <dt>{{ t('promotion.code') }}</dt>
      <dd>{{ promotion.code }}</dd>
      <dt>{{ t('promotion.name') }}</dt>
      <dd>{{ promotion.name }}</dd>
      <dt>{{ t('promotion.promotionType') }}</dt>
      <dd>{{ promotion.promotionType }}</dd>
      <template v-if="promotion.promotionType === 'BuyXGetY'">
        <dt>{{ t('promotion.buyQuantity') }}</dt>
        <dd>{{ promotion.buyQuantity }}</dd>
        <dt>{{ t('promotion.getQuantity') }}</dt>
        <dd>{{ promotion.getQuantity }}</dd>
      </template>
      <template v-else>
        <dt>{{ t('promotion.discountValue') }}</dt>
        <dd>{{ promotion.discountValue }}</dd>
      </template>
      <dt>{{ t('promotion.customerCategory') }}</dt>
      <dd>{{ promotion.customerCategory ?? '-' }}</dd>
      <dt>{{ t('promotion.productCategory') }}</dt>
      <dd>{{ promotion.productCategory ?? '-' }}</dd>
      <dt>{{ t('promotion.effectiveFrom') }}</dt>
      <dd>{{ promotion.effectiveFrom }}</dd>
      <dt>{{ t('promotion.effectiveTo') }}</dt>
      <dd>{{ promotion.effectiveTo ?? '-' }}</dd>
      <dt>{{ t('promotion.priority') }}</dt>
      <dd>{{ promotion.priority }}</dd>
      <dt>{{ t('promotion.ruleDefinition') }}</dt>
      <dd>{{ promotion.ruleDefinitionId ?? t('promotion.notLinkedYet') }}</dd>
    </dl>

    <div class="promotion-detail__actions">
      <Button
        v-if="['Draft', 'Inactive'].includes(promotion.status) && auth.hasPermission('Sales.Promotion.Activate')"
        :label="t('promotion.activate')"
        severity="success"
        :loading="busy"
        @click="activate"
      />
      <Button
        v-if="promotion.status === 'Active' && auth.hasPermission('Sales.Promotion.Deactivate')"
        :label="t('promotion.deactivate')"
        severity="secondary"
        :loading="busy"
        @click="deactivate"
      />
      <Button
        v-if="['Active', 'Inactive'].includes(promotion.status) && auth.hasPermission('Sales.Promotion.Deactivate')"
        :label="t('promotion.expire')"
        severity="warn"
        :loading="busy"
        @click="expire"
      />
      <Button
        v-if="['Inactive', 'Expired'].includes(promotion.status) && auth.hasPermission('Sales.Promotion.Archive')"
        :label="t('promotion.archive')"
        severity="danger"
        text
        :loading="busy"
        @click="archive"
      />
      <Button
        v-if="['Active', 'Inactive'].includes(promotion.status) && auth.hasPermission('Sales.Promotion.Create')"
        :label="t('promotion.newVersion')"
        severity="info"
        outlined
        :loading="busy"
        @click="createNewVersion"
      />
    </div>
  </div>
</template>

<style scoped>
.promotion-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.promotion-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.promotion-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
}
</style>
