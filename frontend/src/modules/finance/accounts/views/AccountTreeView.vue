<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import Tree from 'primevue/tree'
import Tag from 'primevue/tag'
import type { TreeNode } from 'primevue/treenode'
import { accountsApi } from '../api'
import type { AccountTreeNodeDto } from '../types'

const loading = ref(false)
const errorMessage = ref<string | null>(null)
const roots = ref<AccountTreeNodeDto[]>([])
const selectedAccount = ref<AccountTreeNodeDto | null>(null)

function toTreeNode(account: AccountTreeNodeDto): TreeNode {
  return {
    key: account.id,
    label: `${account.accountCode} - ${account.accountName}`,
    data: account,
    children: account.children.map(toTreeNode)
  }
}

const treeNodes = computed<TreeNode[]>(() => roots.value.map(toTreeNode))

async function load() {
  loading.value = true
  errorMessage.value = null
  try {
    roots.value = await accountsApi.getTree()
  } catch {
    errorMessage.value = 'Failed to load the Account Tree.'
  } finally {
    loading.value = false
  }
}

function onNodeSelect(node: TreeNode) {
  selectedAccount.value = (node.data as AccountTreeNodeDto) ?? null
}

function statusSeverity(status: string): 'success' | 'warn' | 'danger' | 'secondary' {
  switch (status) {
    case 'Active':
      return 'success'
    case 'Inactive':
      return 'warn'
    case 'Closed':
      return 'danger'
    default:
      return 'secondary'
  }
}

onMounted(load)
</script>

<template>
  <div class="account-tree">
    <div class="account-tree__header">
      <h1>Account Tree</h1>
    </div>

    <p class="account-tree__hint">
      A read-only, computed view of the full Chart of Accounts tree for the current Company (Business Rule
      11) - built in memory from the flat Account list via <code>ParentAccountId</code>, never materialized
      or cached. Use Chart of Accounts to create, edit, reparent or change an Account's status.
    </p>

    <p v-if="errorMessage" class="account-tree__error">{{ errorMessage }}</p>

    <div class="account-tree__layout">
      <div class="account-tree__browser">
        <Tree
          :value="treeNodes"
          :loading="loading"
          selectionMode="single"
          :selectionKeys="selectedAccount ? { [selectedAccount.id]: true } : {}"
          @node-select="onNodeSelect"
        >
          <template #default="{ node }">
            <span class="account-tree__node">
              <span>{{ node.label }}</span>
              <Tag :value="node.data.status" :severity="statusSeverity(node.data.status)" />
            </span>
          </template>
        </Tree>
        <p v-if="!loading && treeNodes.length === 0" class="account-tree__empty">No Accounts found for this Company yet.</p>
      </div>

      <div class="account-tree__panel">
        <template v-if="selectedAccount">
          <h2>{{ selectedAccount.accountCode }}</h2>
          <dl class="account-tree__details">
            <dt>Account Name</dt>
            <dd>{{ selectedAccount.accountName }}</dd>
            <dt>Account Group</dt>
            <dd>{{ selectedAccount.accountGroup }}</dd>
            <dt>Account Category</dt>
            <dd>{{ selectedAccount.accountCategory }}</dd>
            <dt>Account Type</dt>
            <dd>{{ selectedAccount.accountType }}</dd>
            <dt>Status</dt>
            <dd><Tag :value="selectedAccount.status" :severity="statusSeverity(selectedAccount.status)" /></dd>
            <dt>Children</dt>
            <dd>{{ selectedAccount.children.length }}</dd>
          </dl>
        </template>
        <p v-else class="account-tree__empty">Select an Account in the tree to see its details.</p>
      </div>
    </div>
  </div>
</template>

<style scoped>
.account-tree__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.account-tree__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.account-tree__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.account-tree__layout {
  display: flex;
  gap: 1.5rem;
  align-items: flex-start;
}
.account-tree__browser {
  flex: 2;
  min-width: 20rem;
}
.account-tree__panel {
  flex: 1;
  min-width: 16rem;
  border: 1px solid var(--p-surface-border, #ddd);
  border-radius: 8px;
  padding: 1rem;
}
.account-tree__node {
  display: inline-flex;
  align-items: center;
  gap: 0.5rem;
}
.account-tree__details {
  display: grid;
  grid-template-columns: auto 1fr;
  gap: 0.35rem 0.75rem;
  margin: 0;
}
.account-tree__details dt {
  color: var(--p-text-muted-color, #6b7280);
}
.account-tree__details dd {
  margin: 0;
}
.account-tree__empty {
  color: var(--p-text-muted-color, #6b7280);
}
</style>
