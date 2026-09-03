<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import Tag from 'primevue/tag'
import { cashAccountsApi } from '../api'
import type { CashAccountDto, CashBalanceDto } from '../types'

const route = useRoute()
const id = route.params.id as string

const account = ref<CashAccountDto | null>(null)
const balance = ref<CashBalanceDto | null>(null)

async function load() {
  account.value = await cashAccountsApi.getById(id)
  balance.value = await cashAccountsApi.getBalance(id)
}

function statusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
  switch (status) {
    case 'Active':
      return 'success'
    case 'Inactive':
      return 'warn'
    case 'Closed':
      return 'secondary'
    default:
      return 'info'
  }
}

onMounted(load)
</script>

<template>
  <div v-if="account" class="cash-account-detail">
    <div class="cash-account-detail__header">
      <h1>{{ account.accountCode }} - {{ account.accountName }}</h1>
      <Tag :value="account.status" :severity="statusSeverity(account.status)" />
    </div>

    <dl class="cash-account-detail__meta">
      <dt>Type</dt>
      <dd>{{ account.cashAccountType }}</dd>
      <dt>Linked GL Account</dt>
      <dd>{{ account.linkedGlAccountId }}</dd>
      <dt>Currency</dt>
      <dd>{{ account.currencyId ?? '-' }}</dd>
      <dt>Custodian</dt>
      <dd>{{ account.custodian ?? '-' }}</dd>
      <dt>Opening Balance</dt>
      <dd>{{ account.openingBalance }}</dd>
      <dt>Current Balance</dt>
      <dd>{{ balance ? balance.currentBalance.toFixed(2) : '...' }}</dd>
    </dl>
  </div>
</template>

<style scoped>
.cash-account-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.cash-account-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
</style>
