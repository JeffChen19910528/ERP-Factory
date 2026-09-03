<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Textarea from 'primevue/textarea'
import Select from 'primevue/select'
import { useAuthStore } from '../../../../../stores/auth'
import { dashboardDefinitionsApi } from '../api'
import DashboardRenderer from '../../components/DashboardRenderer.vue'
import type {
  ChartType,
  DashboardDataDto,
  DashboardDefinitionDto,
  KpiAggregation,
  WidgetDataDto,
  WidgetType
} from '../types'

const props = defineProps<{ id: string }>()
const router = useRouter()
const auth = useAuthStore()

const definition = ref<DashboardDefinitionDto | null>(null)
const renderedData = ref<DashboardDataDto | null>(null)
const renderError = ref<string | null>(null)
const loading = ref(false)

// New-widget form state. Parameter values / series columns follow the same "edited as JSON in a minimal
// admin editor" precedent Reporting's ReportDefinitionCreateView established, rather than a bespoke
// drag-and-drop builder - documented as a follow-up polish item in the module README.
const widgetType = ref<WidgetType>('KpiCard')
const widgetTitle = ref('')
const providerKey = ref('Core.AuditLog')
const valueColumn = ref('EntityId')
const aggregation = ref<KpiAggregation>('Count')
const chartType = ref<ChartType>('Bar')
const labelColumn = ref('')
const row = ref(0)
const column = ref(0)
const width = ref(4)
const height = ref(2)
const parameterValuesJson = ref('[]')
const seriesColumnsJson = ref('[]')
const widgetError = ref<string | null>(null)
const addingWidget = ref(false)

const widgetTypeOptions: WidgetType[] = ['KpiCard', 'Chart', 'Table']
const aggregationOptions: KpiAggregation[] = ['Sum', 'Count', 'Average', 'Min', 'Max']
const chartTypeOptions: ChartType[] = ['Line', 'Bar', 'Pie', 'Donut']

async function loadDefinition() {
  loading.value = true
  try {
    definition.value = await dashboardDefinitionsApi.getById(props.id)
  } finally {
    loading.value = false
  }
}

async function loadRenderedData() {
  if (!definition.value || definition.value.status !== 'Active') {
    renderedData.value = null
    return
  }

  renderError.value = null
  try {
    renderedData.value = await dashboardDefinitionsApi.getData(props.id)
  } catch (e) {
    renderError.value = e instanceof Error ? e.message : 'Failed to render dashboard data.'
  }
}

async function refresh() {
  await loadDefinition()
  await loadRenderedData()
}

async function activate() {
  await dashboardDefinitionsApi.activate(props.id)
  await refresh()
}

async function deactivate() {
  await dashboardDefinitionsApi.deactivate(props.id)
  await refresh()
}

async function archive() {
  await dashboardDefinitionsApi.archive(props.id)
  await refresh()
}

async function removeWidget(widgetId: string) {
  await dashboardDefinitionsApi.removeWidget(props.id, widgetId)
  await refresh()
}

async function addWidget() {
  widgetError.value = null
  addingWidget.value = true
  try {
    const parameterValues = JSON.parse(parameterValuesJson.value)
    const seriesColumns = JSON.parse(seriesColumnsJson.value)

    await dashboardDefinitionsApi.addWidget(props.id, {
      widgetType: widgetType.value,
      title: widgetTitle.value,
      providerKey: providerKey.value,
      valueColumn: widgetType.value === 'KpiCard' ? valueColumn.value : null,
      aggregation: widgetType.value === 'KpiCard' ? aggregation.value : null,
      comparePriorPeriod: false,
      chartType: widgetType.value === 'Chart' ? chartType.value : null,
      labelColumn: widgetType.value === 'Chart' ? labelColumn.value : null,
      row: row.value,
      column: column.value,
      width: width.value,
      height: height.value,
      refreshIntervalSeconds: null,
      drillDownTargetType: 'None',
      drillDownTargetId: null,
      parameterValues,
      seriesColumns
    })

    widgetTitle.value = ''
    await refresh()
  } catch (e) {
    widgetError.value = e instanceof Error ? e.message : 'Failed to add widget.'
  } finally {
    addingWidget.value = false
  }
}

function onDrilldown(widget: WidgetDataDto) {
  // The frontend resolves navigation from the widget's declared DrillDownTarget (data, not per-widget
  // code) - a full router-integrated drill-down is a follow-up; this proves the data round-trips.
  window.alert(`Drill down: ${widget.drillDownTargetType} -> ${widget.drillDownTargetId}`)
}

onMounted(refresh)
</script>

<template>
  <div v-if="definition" class="dashboard-definition-detail">
    <div class="dashboard-definition-detail__header">
      <div>
        <h1>{{ definition.name }}</h1>
        <p class="dashboard-definition-detail__meta">
          {{ definition.code }} - {{ definition.category }} - <Tag :value="definition.status" />
        </p>
      </div>
      <div class="dashboard-definition-detail__actions">
        <Button
          v-if="definition.status === 'Draft' || definition.status === 'Inactive'"
          label="Activate"
          v-show="auth.hasPermission('Dashboard.Definition.Activate')"
          @click="activate"
        />
        <Button
          v-if="definition.status === 'Active'"
          label="Deactivate"
          severity="secondary"
          v-show="auth.hasPermission('Dashboard.Definition.Deactivate')"
          @click="deactivate"
        />
        <Button
          v-if="definition.status === 'Inactive'"
          label="Archive"
          severity="danger"
          v-show="auth.hasPermission('Dashboard.Definition.Archive')"
          @click="archive"
        />
        <Button label="Back" severity="secondary" @click="router.push('/core/dashboards')" />
      </div>
    </div>

    <section v-if="definition.status === 'Active'" class="dashboard-definition-detail__render">
      <h2>Live Render</h2>
      <p v-if="renderError" class="error">{{ renderError }}</p>
      <DashboardRenderer v-else-if="renderedData" :data="renderedData" @drilldown="onDrilldown" />
    </section>

    <section class="dashboard-definition-detail__widgets">
      <h2>Widgets</h2>
      <ul>
        <li v-for="widget in definition.widgets" :key="widget.id" class="dashboard-definition-detail__widget-row">
          <span>{{ widget.title }} ({{ widget.widgetType }} - {{ widget.providerKey }})</span>
          <Button
            v-if="auth.hasPermission('Dashboard.Widget.Manage')"
            label="Remove"
            severity="danger"
            size="small"
            @click="removeWidget(widget.id)"
          />
        </li>
      </ul>

      <div v-if="auth.hasPermission('Dashboard.Widget.Manage')" class="dashboard-definition-detail__add-widget">
        <h3>Add Widget</h3>
        <div class="field">
          <label>Widget Type</label>
          <Select v-model="widgetType" :options="widgetTypeOptions" />
        </div>
        <div class="field">
          <label>Title</label>
          <InputText v-model="widgetTitle" />
        </div>
        <div class="field">
          <label>Provider Key</label>
          <InputText v-model="providerKey" placeholder="Core.AuditLog / Core.ReportExecutionHistory" />
        </div>
        <template v-if="widgetType === 'KpiCard'">
          <div class="field">
            <label>Value Column</label>
            <InputText v-model="valueColumn" />
          </div>
          <div class="field">
            <label>Aggregation</label>
            <Select v-model="aggregation" :options="aggregationOptions" />
          </div>
        </template>
        <template v-if="widgetType === 'Chart'">
          <div class="field">
            <label>Chart Type</label>
            <Select v-model="chartType" :options="chartTypeOptions" />
          </div>
          <div class="field">
            <label>Label Column</label>
            <InputText v-model="labelColumn" />
          </div>
        </template>
        <div class="dashboard-definition-detail__grid-fields">
          <div class="field">
            <label>Row</label>
            <InputNumber v-model="row" :min="0" />
          </div>
          <div class="field">
            <label>Column</label>
            <InputNumber v-model="column" :min="0" />
          </div>
          <div class="field">
            <label>Width</label>
            <InputNumber v-model="width" :min="1" />
          </div>
          <div class="field">
            <label>Height</label>
            <InputNumber v-model="height" :min="1" />
          </div>
        </div>
        <div class="field">
          <label>Parameter Values (JSON array of {{ '{ name, value }' }})</label>
          <Textarea v-model="parameterValuesJson" rows="3" />
        </div>
        <div v-if="widgetType === 'Chart'" class="field">
          <label>Series Columns (JSON array of {{ '{ columnName, seriesLabel, order }' }})</label>
          <Textarea v-model="seriesColumnsJson" rows="3" />
        </div>

        <p v-if="widgetError" class="error">{{ widgetError }}</p>
        <Button label="Add Widget" :loading="addingWidget" @click="addWidget" />
      </div>
    </section>
  </div>
</template>

<style scoped>
.dashboard-definition-detail__header {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  margin-bottom: 1rem;
}
.dashboard-definition-detail__actions {
  display: flex;
  gap: 0.5rem;
}
.dashboard-definition-detail__meta {
  color: var(--p-text-muted-color, #666);
}
.dashboard-definition-detail__render,
.dashboard-definition-detail__widgets {
  margin-top: 1.5rem;
}
.dashboard-definition-detail__widget-row {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 0.5rem 0;
  border-bottom: 1px solid var(--p-surface-border, #eee);
}
.dashboard-definition-detail__add-widget {
  margin-top: 1rem;
  max-width: 640px;
}
.dashboard-definition-detail__grid-fields {
  display: grid;
  grid-template-columns: repeat(4, 1fr);
  gap: 0.5rem;
}
.field {
  margin-bottom: 1rem;
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}
.error {
  color: var(--p-red-500, #dc2626);
}
</style>
