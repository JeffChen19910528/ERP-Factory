<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import { fixedAssetsApi } from '../api'
import { assetCategoriesApi } from '../../asset-categories/api'
import { useAuthStore } from '../../../../stores/auth'
import { FIXED_ASSET_STATUSES, type CreateFixedAssetRequest, type FixedAssetDto, type FixedAssetStatus } from '../types'
import type { AssetCategoryDto } from '../../asset-categories/types'

const auth = useAuthStore()
const router = useRouter()

const assets = ref<FixedAssetDto[]>([])
const categories = ref<AssetCategoryDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const filterAssetCategoryId = ref<string | null>(null)
const filterStatus = ref<FixedAssetStatus | null>(null)
const filterDepartmentId = ref<string | null>(null)

const showCreateDialog = ref(false)
const saving = ref(false)

const createForm = reactive<CreateFixedAssetRequest>({
  assetName: '',
  assetCategoryId: '',
  warehouseLocationId: '',
  locationDescription: '',
  departmentId: '',
  custodianName: '',
  remark: ''
})

const categoryOptions = computed(() => categories.value.map((c) => ({ label: `${c.categoryCode} - ${c.categoryName}`, value: c.id })))

function categoryLabel(id: string): string {
  const option = categoryOptions.value.find((o) => o.value === id)
  return option ? option.label : id
}

function resetCreateForm() {
  createForm.assetName = ''
  createForm.assetCategoryId = ''
  createForm.warehouseLocationId = ''
  createForm.locationDescription = ''
  createForm.departmentId = ''
  createForm.custodianName = ''
  createForm.remark = ''
}

async function load() {
  loading.value = true
  try {
    const result = await fixedAssetsApi.search(1, 100, {
      assetCategoryId: filterAssetCategoryId.value,
      status: filterStatus.value,
      departmentId: filterDepartmentId.value
    })
    assets.value = result.items
  } finally {
    loading.value = false
  }
}

async function loadCategories() {
  const result = await assetCategoriesApi.search(1, 500, { status: 'Active' })
  categories.value = result.items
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
    await fixedAssetsApi.create({
      assetName: createForm.assetName,
      assetCategoryId: createForm.assetCategoryId,
      warehouseLocationId: createForm.warehouseLocationId || null,
      locationDescription: createForm.locationDescription || null,
      departmentId: createForm.departmentId || null,
      custodianName: createForm.custodianName || null,
      remark: createForm.remark || null
    })
    showCreateDialog.value = false
    await load()
  } catch {
    errorMessage.value = 'Failed to create Fixed Asset. The Asset Category must exist and be Active.'
  } finally {
    saving.value = false
  }
}

function openDetail(asset: FixedAssetDto) {
  router.push({ name: 'finance-fixed-asset-detail', params: { id: asset.id } })
}

function statusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
  switch (status) {
    case 'InService':
      return 'success'
    case 'Acquired':
      return 'info'
    case 'Disposed':
    case 'Retired':
      return 'secondary'
    default:
      return 'warn'
  }
}

onMounted(() => {
  load()
  loadCategories()
})
</script>

<template>
  <div class="fixed-asset-list">
    <div class="fixed-asset-list__header">
      <h1>Fixed Assets</h1>
      <Button
        v-if="auth.hasPermission('Finance.FixedAsset.Create')"
        label="New Fixed Asset"
        icon="pi pi-plus"
        @click="openCreateDialog"
      />
    </div>

    <p class="fixed-asset-list__hint">
      A Fixed Asset is created as Draft, then Acquired, then submitted for Capitalization approval - which
      posts a Voucher and moves it straight to In Service. From In Service it can be Transferred, Revalued, or
      submitted for Disposal/Retirement.
    </p>

    <div class="fixed-asset-list__filters">
      <Select
        v-model="filterAssetCategoryId" :options="categoryOptions" optionLabel="label" optionValue="value"
        placeholder="All Asset Categories" showClear filter @change="load"
      />
      <Select v-model="filterStatus" :options="FIXED_ASSET_STATUSES" placeholder="All Statuses" showClear @change="load" />
      <InputText v-model="filterDepartmentId" placeholder="Department Id" @change="load" />
    </div>

    <p v-if="errorMessage" class="fixed-asset-list__error">{{ errorMessage }}</p>

    <DataTable :value="assets" :loading="loading" dataKey="id">
      <Column field="assetNumber" header="Asset Number" />
      <Column field="assetName" header="Name" />
      <Column header="Category">
        <template #body="{ data }">{{ categoryLabel(data.assetCategoryId) }}</template>
      </Column>
      <Column header="Capitalized Cost">
        <template #body="{ data }">{{ data.capitalizedCost }}</template>
      </Column>
      <Column header="Location">
        <template #body="{ data }">{{ data.locationDescription ?? '-' }}</template>
      </Column>
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="statusSeverity(data.status)" />
        </template>
      </Column>
      <Column header="Actions">
        <template #body="{ data }">
          <Button label="View" size="small" text @click="openDetail(data)" />
        </template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showCreateDialog" header="New Fixed Asset" modal :style="{ width: '32rem' }">
      <p class="fixed-asset-list__hint">
        A new Fixed Asset always starts as Draft - only the identifying/expected fields are collected here.
        Acquisition Date/Cost/Supplier/Currency are collected separately once it is Acquired.
      </p>
      <div class="fixed-asset-list__field">
        <label for="assetName">Asset Name</label>
        <InputText id="assetName" v-model="createForm.assetName" />
      </div>
      <div class="fixed-asset-list__field">
        <label for="assetCategoryId">Asset Category</label>
        <Select
          id="assetCategoryId" v-model="createForm.assetCategoryId" :options="categoryOptions"
          optionLabel="label" optionValue="value" filter placeholder="Select an Active Asset Category"
        />
      </div>
      <div class="fixed-asset-list__field">
        <label for="warehouseLocationId">Warehouse Location Id (optional)</label>
        <InputText id="warehouseLocationId" v-model="createForm.warehouseLocationId" />
      </div>
      <div class="fixed-asset-list__field">
        <label for="locationDescription">Location Description (optional)</label>
        <InputText id="locationDescription" v-model="createForm.locationDescription" />
      </div>
      <div class="fixed-asset-list__field">
        <label for="departmentId">Department Id (optional)</label>
        <InputText id="departmentId" v-model="createForm.departmentId" />
      </div>
      <div class="fixed-asset-list__field">
        <label for="custodianName">Custodian Name (optional)</label>
        <InputText id="custodianName" v-model="createForm.custodianName" />
      </div>
      <div class="fixed-asset-list__field">
        <label for="remark">Remark (optional)</label>
        <InputText id="remark" v-model="createForm.remark" />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showCreateDialog = false" />
        <Button label="Save" :loading="saving" @click="save" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.fixed-asset-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.fixed-asset-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.fixed-asset-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
.fixed-asset-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.fixed-asset-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
</style>
