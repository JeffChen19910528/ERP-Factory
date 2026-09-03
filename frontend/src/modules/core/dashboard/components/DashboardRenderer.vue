<script setup lang="ts">
import { computed } from 'vue'
import Tag from 'primevue/tag'
import type { ChartWidgetData, DashboardDataDto, WidgetDataDto } from '../dashboard-definitions/types'

/**
 * The Dashboard Framework's reusable rendering component - any current or future module's dashboard is
 * this same component fed a different DashboardDataDto payload; it contains zero business logic, only
 * WidgetType-driven layout/shape decisions (per CLAUDE.md's "No business logic inside UI").
 *
 * Chart rendering uses a small dependency-free inline-SVG bar/line renderer rather than a charting
 * library, because none is installed in this repo's package.json yet (checked: no chart.js / primevue
 * Chart usage anywhere in frontend/). This keeps the framework buildable without an additional npm
 * dependency in this pass - swapping in a real charting library (e.g. PrimeVue's Chart, backed by
 * Chart.js) is a documented, low-risk follow-up once one is adopted (see module README).
 */
const props = defineProps<{
  data: DashboardDataDto
}>()

const emit = defineEmits<{
  drilldown: [widget: WidgetDataDto]
}>()

const columnCount = 12

function gridStyle(widget: WidgetDataDto) {
  return {
    gridColumn: `${widget.column + 1} / span ${Math.min(widget.width, columnCount)}`,
    gridRow: `${widget.row + 1} / span ${widget.height}`
  }
}

function deltaClass(delta: number | null) {
  if (delta === null) return ''
  return delta >= 0 ? 'dashboard-renderer__delta--up' : 'dashboard-renderer__delta--down'
}

function maxValue(chart: ChartWidgetData): number {
  const values = chart.series.flatMap((s) => s.values).filter((v): v is number => v !== null)
  return values.length > 0 ? Math.max(...values, 0) : 1
}

const sortedWidgets = computed(() => [...props.data.widgets].sort((a, b) => a.row - b.row || a.column - b.column))

function onWidgetClick(widget: WidgetDataDto) {
  if (widget.drillDownTargetType !== 'None') {
    emit('drilldown', widget)
  }
}
</script>

<template>
  <div class="dashboard-renderer">
    <div class="dashboard-renderer__grid">
      <div
        v-for="widget in sortedWidgets"
        :key="widget.widgetId"
        class="dashboard-renderer__widget"
        :class="{ 'dashboard-renderer__widget--clickable': widget.drillDownTargetType !== 'None' }"
        :style="gridStyle(widget)"
        @click="onWidgetClick(widget)"
      >
        <div class="dashboard-renderer__widget-title">{{ widget.title }}</div>

        <p v-if="widget.errorMessage" class="dashboard-renderer__error">{{ widget.errorMessage }}</p>

        <template v-else-if="widget.widgetType === 'KpiCard' && widget.kpi">
          <div class="dashboard-renderer__kpi-value">{{ widget.kpi.value.toLocaleString() }}</div>
          <div v-if="widget.kpi.deltaPercentage !== null" class="dashboard-renderer__delta" :class="deltaClass(widget.kpi.deltaPercentage)">
            {{ widget.kpi.deltaPercentage >= 0 ? '▲' : '▼' }} {{ Math.abs(widget.kpi.deltaPercentage).toFixed(1) }}%
            <span class="dashboard-renderer__delta-label">vs prior period</span>
          </div>
        </template>

        <template v-else-if="widget.widgetType === 'Chart' && widget.chart">
          <svg viewBox="0 0 100 40" preserveAspectRatio="none" class="dashboard-renderer__chart">
            <g v-for="(series, seriesIndex) in widget.chart.series" :key="series.name">
              <rect
                v-for="(value, i) in series.values"
                :key="i"
                :x="(i / widget.chart.labels.length) * 100 + seriesIndex * (100 / widget.chart.labels.length / (widget.chart.series.length + 1))"
                :y="40 - (40 * (value ?? 0)) / maxValue(widget.chart)"
                :width="100 / widget.chart.labels.length / (widget.chart.series.length + 1)"
                :height="(40 * (value ?? 0)) / maxValue(widget.chart)"
                :fill="`hsl(${(seriesIndex * 67) % 360}, 65%, 50%)`"
              />
            </g>
          </svg>
          <div class="dashboard-renderer__chart-legend">
            <span v-for="(series, i) in widget.chart.series" :key="series.name" class="dashboard-renderer__legend-item">
              <span class="dashboard-renderer__legend-swatch" :style="{ background: `hsl(${(i * 67) % 360}, 65%, 50%)` }" />
              {{ series.name }}
            </span>
          </div>
        </template>

        <table v-else-if="widget.widgetType === 'Table' && widget.table" class="dashboard-renderer__table">
          <thead>
            <tr>
              <th v-for="col in widget.table.columns" :key="col">{{ col }}</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="(row, i) in widget.table.rows" :key="i">
              <td v-for="col in widget.table.columns" :key="col">{{ row[col] }}</td>
            </tr>
          </tbody>
        </table>

        <Tag v-if="widget.refreshIntervalSeconds" :value="`refreshes every ${widget.refreshIntervalSeconds}s`" severity="secondary" class="dashboard-renderer__refresh-tag" />
      </div>
    </div>
  </div>
</template>

<style scoped>
.dashboard-renderer__grid {
  display: grid;
  grid-template-columns: repeat(12, 1fr);
  gap: 0.75rem;
}
.dashboard-renderer__widget {
  border: 1px solid var(--p-surface-border, #ddd);
  border-radius: 0.5rem;
  padding: 1rem;
  display: flex;
  flex-direction: column;
  min-height: 6rem;
  overflow: hidden;
}
.dashboard-renderer__widget--clickable {
  cursor: pointer;
}
.dashboard-renderer__widget--clickable:hover {
  border-color: var(--p-primary-color, #6366f1);
}
.dashboard-renderer__widget-title {
  font-weight: 600;
  margin-bottom: 0.5rem;
  color: var(--p-text-muted-color, #666);
  font-size: 0.85rem;
  text-transform: uppercase;
  letter-spacing: 0.02em;
}
.dashboard-renderer__kpi-value {
  font-size: 2.25rem;
  font-weight: 700;
}
.dashboard-renderer__delta {
  font-size: 0.85rem;
  margin-top: 0.25rem;
}
.dashboard-renderer__delta--up {
  color: var(--p-green-600, #16a34a);
}
.dashboard-renderer__delta--down {
  color: var(--p-red-500, #dc2626);
}
.dashboard-renderer__delta-label {
  color: var(--p-text-muted-color, #666);
  margin-left: 0.25rem;
}
.dashboard-renderer__chart {
  width: 100%;
  flex: 1;
  min-height: 4rem;
}
.dashboard-renderer__chart-legend {
  display: flex;
  gap: 0.75rem;
  flex-wrap: wrap;
  margin-top: 0.5rem;
  font-size: 0.8rem;
}
.dashboard-renderer__legend-item {
  display: inline-flex;
  align-items: center;
  gap: 0.3rem;
}
.dashboard-renderer__legend-swatch {
  width: 0.6rem;
  height: 0.6rem;
  border-radius: 2px;
  display: inline-block;
}
.dashboard-renderer__table {
  width: 100%;
  border-collapse: collapse;
  font-size: 0.85rem;
}
.dashboard-renderer__table th,
.dashboard-renderer__table td {
  text-align: left;
  padding: 0.25rem 0.5rem;
  border-bottom: 1px solid var(--p-surface-border, #eee);
}
.dashboard-renderer__error {
  color: var(--p-red-500, #dc2626);
  font-size: 0.85rem;
}
.dashboard-renderer__refresh-tag {
  margin-top: auto;
  align-self: flex-start;
}
</style>
