<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import Button from 'primevue/button'
import Select from 'primevue/select'
import { useAuthStore } from '../../../../stores/auth'
import { financeDashboardApi } from '../api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import DashboardRenderer from '../../../core/dashboard/components/DashboardRenderer.vue'
import type { DashboardDataDto, DashboardDefinitionDto, WidgetDataDto } from '../../../core/dashboard/dashboard-definitions/types'
import { FISCAL_PERIOD_PARAMETERIZED_PROVIDER_KEYS, PROVIDER_DRILLDOWN_ROUTES, type FinanceDashboardProviderKey } from '../types'
import type { FiscalYearDto } from '../../fiscal-years/types'

/**
 * Financial Dashboard (Phase 7 Finance sprint). Renders the "Finance.Overview" DashboardDefinition through
 * the Core Dashboard Framework's own DashboardRenderer.vue - this view owns no business logic and computes
 * no financial figures itself (CLAUDE.md "No business logic inside UI"). It only:
 *   1. Looks up the well-known definition by Code and renders it when Active.
 *   2. Offers a one-time "Set Up Finance Dashboard" provisioning flow when it does not exist yet, gated on
 *      the same Dashboard.Definition.Create / Dashboard.Widget.Manage / Dashboard.Definition.Activate
 *      permissions the provisioning calls themselves require.
 *   3. Offers a "Reconfigure Period" action for the 4 widgets whose provider requires a fiscalPeriodId
 *      parameter - see api.ts's reconfigureFiscalPeriod doc comment for why this exists instead of a
 *      per-request parameter override (GetDashboardDataQuery takes no parameters on the backend).
 *   4. Offers "View Details" links per widget, resolved from the static PROVIDER_DRILLDOWN_ROUTES map
 *      rather than DashboardWidget.DrillDownTarget - that field only supports None/ReportDefinition/
 *      DashboardDefinition on the backend, so it cannot point at an arbitrary Finance route. These links are
 *      rendered as a separate "Drill Into Detail" list below the grid rather than injected inside each
 *      DashboardRenderer card, because DashboardRenderer.vue (owned by the Core Dashboard Framework, never
 *      modified here) exposes no slot for extra per-widget content.
 */

const auth = useAuthStore()

const definition = ref<DashboardDefinitionDto | null>(null)
const renderedData = ref<DashboardDataDto | null>(null)
const notProvisioned = ref(false)

const loading = ref(false)
const errorMessage = ref<string | null>(null)

const fiscalYears = ref<FiscalYearDto[]>([])
const fiscalPeriodId = ref('')

const settingUp = ref(false)
const setupError = ref<string | null>(null)

const reconfiguring = ref(false)
const reconfigureError = ref<string | null>(null)

const canManagePermissions = computed(
  () =>
    auth.hasPermission('Dashboard.Definition.Create') &&
    auth.hasPermission('Dashboard.Widget.Manage') &&
    auth.hasPermission('Dashboard.Definition.Activate')
)

const periodOptions = computed(() =>
  fiscalYears.value.flatMap((year) =>
    year.periods.map((p) => ({ label: `${year.code} - P${p.periodNumber} (${p.startDate} to ${p.endDate})`, value: p.id }))
  )
)

/** widgetId -> providerKey, built from the DashboardDefinition (WidgetDataDto itself carries no
 * providerKey - only the definition's own DashboardWidgetDto does). */
const providerKeyByWidgetId = computed<Record<string, string>>(() => {
  const map: Record<string, string> = {}
  for (const widget of definition.value?.widgets ?? []) {
    map[widget.id] = widget.providerKey
  }
  return map
})

function drilldownRouteName(widget: WidgetDataDto): string | null {
  const providerKey = providerKeyByWidgetId.value[widget.widgetId] as FinanceDashboardProviderKey | undefined
  if (!providerKey) return null
  return PROVIDER_DRILLDOWN_ROUTES[providerKey] ?? null
}

async function loadDefinition() {
  loading.value = true
  errorMessage.value = null
  try {
    const found = await financeDashboardApi.findOverviewDefinition()
    definition.value = found
    notProvisioned.value = found === null
  } catch {
    errorMessage.value = 'Failed to load the Finance Overview dashboard.'
  } finally {
    loading.value = false
  }
}

async function loadRenderedData() {
  if (!definition.value || definition.value.status !== 'Active') {
    renderedData.value = null
    return
  }

  errorMessage.value = null
  try {
    renderedData.value = await financeDashboardApi.getData(definition.value.id)
  } catch {
    errorMessage.value = 'Failed to load Finance dashboard data.'
  }
}

async function refresh() {
  await loadDefinition()
  await loadRenderedData()
}

async function setupDashboard() {
  if (!fiscalPeriodId.value) {
    setupError.value = 'Select a Fiscal Period before setting up the dashboard - Budget vs Actual, Exchange Gain/Loss, Tax Position and the Income Statement summary all need one.'
    return
  }

  setupError.value = null
  settingUp.value = true
  try {
    await financeDashboardApi.setupOverviewDashboard(fiscalPeriodId.value)
    await refresh()
  } catch (e) {
    setupError.value = e instanceof Error ? e.message : 'Failed to set up the Finance dashboard.'
  } finally {
    settingUp.value = false
  }
}

async function reconfigurePeriod() {
  if (!definition.value || !fiscalPeriodId.value) return

  reconfigureError.value = null
  reconfiguring.value = true
  try {
    await financeDashboardApi.reconfigureFiscalPeriod(definition.value, FISCAL_PERIOD_PARAMETERIZED_PROVIDER_KEYS, fiscalPeriodId.value)
    await refresh()
  } catch (e) {
    reconfigureError.value = e instanceof Error ? e.message : 'Failed to reconfigure the reporting period.'
  } finally {
    reconfiguring.value = false
  }
}

onMounted(async () => {
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
  const openPeriod = result.items.flatMap((y) => y.periods).find((p) => p.status === 'Open')
  if (openPeriod) fiscalPeriodId.value = openPeriod.id

  await refresh()
})
</script>

<template>
  <div class="financial-dashboard">
    <div class="financial-dashboard__header">
      <div>
        <h1>Finance Overview</h1>
        <p class="financial-dashboard__hint">
          Company-wide cash &amp; bank position, receivables/payables aging, budget performance, fixed
          assets, exchange gain/loss, tax position, closing status and recent activity - every figure is
          computed by the backend Dashboard Framework, never on this page.
        </p>
      </div>
      <Button v-if="definition && definition.status === 'Active'" label="Refresh" icon="pi pi-refresh" severity="secondary" :loading="loading" @click="refresh" />
    </div>

    <div class="financial-dashboard__field">
      <label for="fiscalPeriodId">Fiscal Period</label>
      <Select
        id="fiscalPeriodId" v-model="fiscalPeriodId" :options="periodOptions" optionLabel="label" optionValue="value"
        filter placeholder="Select a Fiscal Period"
      />
    </div>

    <p v-if="errorMessage" class="financial-dashboard__error">{{ errorMessage }}</p>

    <p v-if="loading" class="financial-dashboard__loading">Loading...</p>

    <template v-else-if="notProvisioned">
      <div class="financial-dashboard__empty">
        <p>The Finance Overview dashboard has not been set up yet.</p>

        <template v-if="canManagePermissions">
          <p v-if="setupError" class="financial-dashboard__error">{{ setupError }}</p>
          <Button label="Set Up Finance Dashboard" icon="pi pi-plus" :loading="settingUp" @click="setupDashboard" />
        </template>
        <p v-else class="financial-dashboard__permission-hint">
          Ask an administrator with Dashboard setup permissions (Dashboard.Definition.Create,
          Dashboard.Widget.Manage, Dashboard.Definition.Activate) to set it up.
        </p>
      </div>
    </template>

    <template v-else-if="definition && definition.status !== 'Active'">
      <p class="financial-dashboard__empty">
        The Finance Overview dashboard exists ({{ definition.status }}) but is not Active yet, so it has no
        live data to render.
      </p>
    </template>

    <template v-else-if="definition && renderedData">
      <div class="financial-dashboard__reconfigure">
        <Button
          v-if="auth.hasPermission('Dashboard.Widget.Manage')"
          label="Reconfigure Period"
          severity="secondary"
          :loading="reconfiguring"
          @click="reconfigurePeriod"
        />
        <p v-if="reconfigureError" class="financial-dashboard__error">{{ reconfigureError }}</p>
        <p class="financial-dashboard__hint">
          Applies the selected Fiscal Period to Budget vs Actual, Exchange Gain/Loss, Tax Position and the
          Income Statement summary widgets. Aging and Fixed Asset widgets always evaluate as-of today (the
          backend default) - this Financial Dashboard vertical slice does not add a per-request as-of-date
          override.
        </p>
      </div>

      <DashboardRenderer :data="renderedData" />

      <section class="financial-dashboard__drilldowns">
        <h2>Drill Into Detail</h2>
        <ul>
          <li v-for="widget in renderedData.widgets" :key="widget.widgetId">
            <span>{{ widget.title }}</span>
            <router-link v-if="drilldownRouteName(widget)" :to="{ name: drilldownRouteName(widget)! }">View Details</router-link>
          </li>
        </ul>
      </section>
    </template>
  </div>
</template>

<style scoped>
.financial-dashboard__header {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  gap: 1rem;
  margin-bottom: 1rem;
}
.financial-dashboard__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 60rem;
}
.financial-dashboard__error {
  color: var(--p-red-500, #dc2626);
  margin: 0.5rem 0;
}
.financial-dashboard__loading {
  color: var(--p-text-muted-color, #6b7280);
}
.financial-dashboard__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 1rem;
  max-width: 24rem;
}
.financial-dashboard__empty {
  color: var(--p-text-muted-color, #6b7280);
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  align-items: flex-start;
}
.financial-dashboard__permission-hint {
  max-width: 40rem;
}
.financial-dashboard__reconfigure {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  align-items: flex-start;
  margin-bottom: 1rem;
}
.financial-dashboard__drilldowns {
  margin-top: 1.5rem;
}
.financial-dashboard__drilldowns ul {
  list-style: none;
  margin: 0;
  padding: 0;
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(16rem, 1fr));
  gap: 0.5rem;
}
.financial-dashboard__drilldowns li {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 0.5rem 0.75rem;
  border: 1px solid var(--p-surface-border, #ddd);
  border-radius: 0.375rem;
}
</style>
