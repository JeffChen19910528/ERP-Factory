<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import Tag from 'primevue/tag'
import { bankAccountsApi } from '../api'
import type { BankAccountDto, BankBalanceDto } from '../types'

const route = useRoute()
const id = route.params.id as string

const account = ref<BankAccountDto | null>(null)
const balance = ref<BankBalanceDto | null>(null)

async function load() {
  account.value = await bankAccountsApi.getById(id)
  balance.value = await bankAccountsApi.getBalance(id)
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
  <div v-if="account" class="bank-account-detail">
    <div class="bank-account-detail__header">
      <h1>{{ account.accountCode }} - {{ account.accountName }}</h1>
      <Tag :value="account.status" :severity="statusSeverity(account.status)" />
    </div>

    <dl class="bank-account-detail__meta">
      <dt>Bank Name</dt>
      <dd>{{ account.bankName }}</dd>
      <dt>Branch Name</dt>
      <dd>{{ account.branchName ?? '-' }}</dd>
      <dt>Account Number</dt>
      <dd>{{ account.accountNumber }}</dd>
      <dt>IBAN</dt>
      <dd>{{ account.iban ?? '-' }}</dd>
      <dt>SWIFT Code</dt>
      <dd>{{ account.swiftCode ?? '-' }}</dd>
      <dt>Linked GL Account</dt>
      <dd>{{ account.linkedGlAccountId }}</dd>
      <dt>Currency</dt>
      <dd>{{ account.currencyId ?? '-' }}</dd>
      <dt>Opening Balance</dt>
      <dd>{{ account.openingBalance }}</dd>
      <dt>Opening Balance Date</dt>
      <dd>{{ account.openingBalanceDate }}</dd>
      <dt>Current Balance</dt>
      <dd>{{ balance ? balance.currentBalance.toFixed(2) : '...' }}</dd>
    </dl>
  </div>
</template>

<style scoped>
.bank-account-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.bank-account-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
</style>
