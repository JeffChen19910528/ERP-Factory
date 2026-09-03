<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Select from 'primevue/select'
import { assetCategoriesApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import {
  ASSET_CATEGORY_STATUSES,
  ASSET_CLASSES,
  type AssetCategoryDto,
  type AssetCategoryStatus,
  type CreateAssetCategoryRequest,
  type UpdateAssetCategoryRequest
} from '../types'

const auth = useAuthStore()
const categories = ref<AssetCategoryDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const filterStatus = ref<AssetCategoryStatus | null>(null)

const showCreateDialog = ref(false)
const showUpdateDialog = ref(false)
const saving = ref(false)

const createForm = reactive<CreateAssetCategoryRequest>({
  categoryCode: '',
  categoryName: '',
  assetClass: 'Machinery',
  assetAccountId: '',
  accumulatedDepreciationAccountId: '',
  depreciationExpenseAccountId: '',
  defaultUsefulLifeMonths: null
})

function resetCreateForm() {
  createForm.categoryCode = ''
  createForm.categoryName = ''
  createForm.assetClass = 'Machinery'
  createForm.assetAccountId = ''
  createForm.accumulatedDepreciationAccountId = ''
  createForm.depreciationExpenseAccountId = ''
  createForm.defaultUsefulLifeMonths = null
}

const updatingCategory = ref<AssetCategoryDto | null>(null)
const updateForm = reactive<UpdateAssetCategoryRequest>({
  categoryName: '',
  assetClass: 'Machinery',
  assetAccountId: '',
  accumulatedDepreciationAccountId: '',
  depreciationExpenseAccountId: '',
  defaultUsefulLifeMonths: null
})

async function load() {
  loading.value = true
  try {
    const result = await assetCategoriesApi.search(1, 100, { status: filterStatus.value })
    categories.value = result.items
  } finally {
    loading.value = false
  }
}

function openCreateDialog() {
  resetCreateForm()
  errorMessage.value = null
  showCreateDialog.value = true
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    await assetCategoriesApi.create({
      categoryCode: createForm.categoryCode,
      categoryName: createForm.categoryName,
      assetClass: createForm.assetClass,
      assetAccountId: createForm.assetAccountId,
      accumulatedDepreciationAccountId: createForm.accumulatedDepreciationAccountId || null,
      depreciationExpenseAccountId: createForm.depreciationExpenseAccountId || null,
      defaultUsefulLifeMonths: createForm.defaultUsefulLifeMonths || null
    })
    showCreateDialog.value = false
    await load()
  } catch {
    errorMessage.value =
      'Failed to create Asset Category. The Category Code must be unique within the Company and the Asset Account must exist.'
  } finally {
    saving.value = false
  }
}

function openUpdateDialog(category: AssetCategoryDto) {
  updatingCategory.value = category
  updateForm.categoryName = category.categoryName
  updateForm.assetClass = category.assetClass
  updateForm.assetAccountId = category.assetAccountId
  updateForm.accumulatedDepreciationAccountId = category.accumulatedDepreciationAccountId ?? ''
  updateForm.depreciationExpenseAccountId = category.depreciationExpenseAccountId ?? ''
  updateForm.defaultUsefulLifeMonths = category.defaultUsefulLifeMonths ?? null
  errorMessage.value = null
  showUpdateDialog.value = true
}

async function saveUpdate() {
  if (!updatingCategory.value) return
  saving.value = true
  errorMessage.value = null
  try {
    await assetCategoriesApi.update(updatingCategory.value.id, {
      categoryName: updateForm.categoryName,
      assetClass: updateForm.assetClass,
      assetAccountId: updateForm.assetAccountId,
      accumulatedDepreciationAccountId: updateForm.accumulatedDepreciationAccountId || null,
      depreciationExpenseAccountId: updateForm.depreciationExpenseAccountId || null,
      defaultUsefulLifeMonths: updateForm.defaultUsefulLifeMonths || null
    })
    showUpdateDialog.value = false
    await load()
  } catch {
    errorMessage.value = 'Failed to update Asset Category. The Asset Account must exist.'
  } finally {
    saving.value = false
  }
}

async function withAction(action: () => Promise<void>) {
  try {
    await action()
    await load()
  } catch {
    errorMessage.value = 'Action failed - the Asset Category may have changed since it was loaded.'
  }
}

const activate = (id: string) => withAction(() => assetCategoriesApi.activate(id))
const deactivate = (id: string) => withAction(() => assetCategoriesApi.deactivate(id))

function statusSeverity(status: string): 'success' | 'warn' | 'secondary' {
  switch (status) {
    case 'Active':
      return 'success'
    case 'Inactive':
      return 'warn'
    default:
      return 'secondary'
  }
}

onMounted(load)
</script>

<template>
  <div class="asset-category-list">
    <div class="asset-category-list__header">
      <h1>Asset Categories</h1>
      <Button
        v-if="auth.hasPermission('Finance.AssetCategory.Create')"
        label="New Asset Category"
        icon="pi pi-plus"
        @click="openCreateDialog"
      />
    </div>

    <p class="asset-category-list__hint">
      An Asset Category is Fixed Asset's own classification master data - the Asset Account, Accumulated
      Depreciation Account and Depreciation Expense Account it carries default which Chart of Accounts
      accounts a Fixed Asset in this Category posts against at Capitalize/Depreciate/Dispose time.
    </p>

    <div class="asset-category-list__filters">
      <Select v-model="filterStatus" :options="ASSET_CATEGORY_STATUSES" placeholder="All Statuses" showClear @change="load" />
    </div>

    <p v-if="errorMessage" class="asset-category-list__error">{{ errorMessage }}</p>

    <DataTable :value="categories" :loading="loading" dataKey="id">
      <Column field="categoryCode" header="Code" />
      <Column field="categoryName" header="Name" />
      <Column field="assetClass" header="Asset Class" />
      <Column header="Default Useful Life">
        <template #body="{ data }">{{ data.defaultUsefulLifeMonths ? `${data.defaultUsefulLifeMonths} months` : '-' }}</template>
      </Column>
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="statusSeverity(data.status)" />
        </template>
      </Column>
      <Column header="Actions">
        <template #body="{ data }">
          <div class="asset-category-list__actions">
            <Button
              v-if="auth.hasPermission('Finance.AssetCategory.Update')"
              label="Edit" size="small" text @click="openUpdateDialog(data)"
            />
            <Button
              v-if="auth.hasPermission('Finance.AssetCategory.Activate') && data.status === 'Inactive'"
              label="Activate" size="small" text @click="activate(data.id)"
            />
            <Button
              v-if="auth.hasPermission('Finance.AssetCategory.Deactivate') && data.status === 'Active'"
              label="Deactivate" size="small" text severity="secondary" @click="deactivate(data.id)"
            />
          </div>
        </template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showCreateDialog" header="New Asset Category" modal :style="{ width: '32rem' }">
      <div class="asset-category-list__field">
        <label for="categoryCode">Category Code</label>
        <InputText id="categoryCode" v-model="createForm.categoryCode" placeholder="e.g. MACH" />
      </div>
      <div class="asset-category-list__field">
        <label for="categoryName">Category Name</label>
        <InputText id="categoryName" v-model="createForm.categoryName" />
      </div>
      <div class="asset-category-list__field">
        <label for="assetClass">Asset Class</label>
        <Select id="assetClass" v-model="createForm.assetClass" :options="ASSET_CLASSES" />
      </div>
      <div class="asset-category-list__field">
        <label for="assetAccountId">Asset Account Id</label>
        <InputText id="assetAccountId" v-model="createForm.assetAccountId" />
      </div>
      <div class="asset-category-list__field">
        <label for="accumulatedDepreciationAccountId">Accumulated Depreciation Account Id (optional)</label>
        <InputText id="accumulatedDepreciationAccountId" v-model="createForm.accumulatedDepreciationAccountId" />
      </div>
      <div class="asset-category-list__field">
        <label for="depreciationExpenseAccountId">Depreciation Expense Account Id (optional)</label>
        <InputText id="depreciationExpenseAccountId" v-model="createForm.depreciationExpenseAccountId" />
      </div>
      <div class="asset-category-list__field">
        <label for="defaultUsefulLifeMonths">Default Useful Life (months, optional)</label>
        <InputNumber id="defaultUsefulLifeMonths" v-model="createForm.defaultUsefulLifeMonths" :min="0" />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showCreateDialog = false" />
        <Button label="Save" :loading="saving" @click="save" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showUpdateDialog" header="Edit Asset Category" modal :style="{ width: '32rem' }">
      <div class="asset-category-list__field">
        <label for="updateCategoryName">Category Name</label>
        <InputText id="updateCategoryName" v-model="updateForm.categoryName" />
      </div>
      <div class="asset-category-list__field">
        <label for="updateAssetClass">Asset Class</label>
        <Select id="updateAssetClass" v-model="updateForm.assetClass" :options="ASSET_CLASSES" />
      </div>
      <div class="asset-category-list__field">
        <label for="updateAssetAccountId">Asset Account Id</label>
        <InputText id="updateAssetAccountId" v-model="updateForm.assetAccountId" />
      </div>
      <div class="asset-category-list__field">
        <label for="updateAccumulatedDepreciationAccountId">Accumulated Depreciation Account Id (optional)</label>
        <InputText id="updateAccumulatedDepreciationAccountId" v-model="updateForm.accumulatedDepreciationAccountId" />
      </div>
      <div class="asset-category-list__field">
        <label for="updateDepreciationExpenseAccountId">Depreciation Expense Account Id (optional)</label>
        <InputText id="updateDepreciationExpenseAccountId" v-model="updateForm.depreciationExpenseAccountId" />
      </div>
      <div class="asset-category-list__field">
        <label for="updateDefaultUsefulLifeMonths">Default Useful Life (months, optional)</label>
        <InputNumber id="updateDefaultUsefulLifeMonths" v-model="updateForm.defaultUsefulLifeMonths" :min="0" />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showUpdateDialog = false" />
        <Button label="Save" :loading="saving" @click="saveUpdate" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.asset-category-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.asset-category-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.asset-category-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
.asset-category-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.asset-category-list__actions {
  display: flex;
  gap: 0.25rem;
  flex-wrap: wrap;
}
.asset-category-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
</style>
