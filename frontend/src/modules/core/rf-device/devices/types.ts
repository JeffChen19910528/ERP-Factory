/** Mirrors ERP.Modules.RfDevice.Application.Devices.Dtos (backend is the source of truth). */
export type RfDeviceType = 'Handheld' | 'VehicleMount' | 'Wearable' | 'Tablet'
export type RfDeviceStatus = 'Registered' | 'Active' | 'Inactive' | 'Retired'

export interface RfDeviceDto {
  id: string
  deviceCode: string
  deviceType: RfDeviceType
  status: RfDeviceStatus
  serialNumber?: string | null
  remark?: string | null
  assignedToUserId?: string | null
  assignedToWarehouseId?: string | null
}

export interface RegisterDeviceRequest {
  deviceCode: string
  deviceType: RfDeviceType
  serialNumber?: string | null
  remark?: string | null
}

export interface AssignDeviceRequest {
  userId?: string | null
  warehouseId?: string | null
}

export interface DeviceOnlineStatusDto {
  deviceId: string
  isOnline: boolean
  activeSessionId?: string | null
  lastHeartbeatAt?: string | null
}

export const RF_DEVICE_TYPES: RfDeviceType[] = ['Handheld', 'VehicleMount', 'Wearable', 'Tablet']
