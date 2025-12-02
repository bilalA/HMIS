"use client";

import { useMemo, useState } from 'react';
import { z } from 'zod';
import { ApiClient } from '@api-client/http';
import { Card } from '@ui/components';
import clsx from 'clsx';

const client = new ApiClient();

const formSchema = z.object({
  organizationId: z.string().uuid(),
  facilityId: z.string().uuid(),
  departmentId: z.string().uuid(),
  patientId: z.string().uuid(),
  providerId: z.string().uuid(),
  startTime: z.string(),
  endTime: z.string(),
  reason: z.string().min(3),
  notes: z.string().optional()
});

export default function SchedulingPage() {
  const [form, setForm] = useState({
    organizationId: '',
    facilityId: '',
    departmentId: '',
    patientId: '',
    providerId: '',
    startTime: '',
    endTime: '',
    reason: '',
    notes: ''
  });
  const [availability, setAvailability] = useState<AvailabilitySlotDto[]>([]);
  const [status, setStatus] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const isFormValid = useMemo(() => {
    const result = formSchema.safeParse(form);
    return result.success;
  }, [form]);

  const handleChange = (field: keyof typeof form) => (event: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) => {
    setForm((current) => ({ ...current, [field]: event.target.value }));
  };

  const fetchAvailability = async () => {
    try {
      setError(null);
      const params = new URLSearchParams({
        providerId: form.providerId,
        departmentId: form.departmentId,
        fromUtc: form.startTime,
        toUtc: form.endTime
      });
      const slots = await client.request<AvailabilitySlotDto[]>(`/api/scheduling/availability?${params.toString()}`);
      setAvailability(slots);
    } catch (err) {
      setError((err as Error).message);
    }
  };

  const submitAppointment = async () => {
    setIsSubmitting(true);
    setStatus(null);
    setError(null);
    try {
      const validated = formSchema.parse(form);
      await client.request<{ appointmentId: string }>(`/api/scheduling/appointments`, {
        method: 'POST',
        body: JSON.stringify({
          ...validated,
          roomId: null
        })
      });
      setStatus('Appointment created');
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <main className="mx-auto flex max-w-5xl flex-col gap-6 p-6">
      <header>
        <h1 className="text-3xl font-semibold">Scheduling cockpit</h1>
        <p className="text-slate-600">Plan time slots, verify availability, and book encounters.</p>
      </header>

      <Card>
        <div className="grid gap-4 md:grid-cols-2">
          <TextField label="Organization" value={form.organizationId} onChange={handleChange('organizationId')} placeholder="11111111-1111-1111-1111-111111111111" />
          <TextField label="Facility" value={form.facilityId} onChange={handleChange('facilityId')} placeholder="22222222-2222-2222-2222-222222222222" />
          <TextField label="Department" value={form.departmentId} onChange={handleChange('departmentId')} placeholder="33333333-3333-3333-3333-333333333333" />
          <TextField label="Provider" value={form.providerId} onChange={handleChange('providerId')} placeholder="44444444-4444-4444-4444-444444444444" />
          <TextField label="Patient" value={form.patientId} onChange={handleChange('patientId')} placeholder="55555555-5555-5555-5555-555555555555" />
          <TextField label="Reason" value={form.reason} onChange={handleChange('reason')} placeholder="Follow-up visit" />
          <TextField label="Start (UTC)" type="datetime-local" value={form.startTime} onChange={handleChange('startTime')} />
          <TextField label="End (UTC)" type="datetime-local" value={form.endTime} onChange={handleChange('endTime')} />
          <div className="md:col-span-2">
            <label className="mb-1 block text-sm font-medium text-slate-700">Notes</label>
            <textarea className="w-full rounded-lg border border-slate-200 p-2" rows={3} value={form.notes} onChange={handleChange('notes')} />
          </div>
        </div>
        <div className="mt-4 flex gap-3">
          <button className="rounded-lg bg-slate-200 px-4 py-2 text-slate-800" type="button" onClick={fetchAvailability} disabled={!isFormValid}>
            Check availability
          </button>
          <button
            className={clsx('rounded-lg px-4 py-2 text-white', isFormValid ? 'bg-emerald-600 hover:bg-emerald-700' : 'bg-slate-300')}
            type="button"
            disabled={!isFormValid || isSubmitting}
            onClick={submitAppointment}
          >
            {isSubmitting ? 'Booking…' : 'Book appointment'}
          </button>
        </div>
        {status && <p className="mt-2 text-sm text-emerald-700">{status}</p>}
        {error && <p className="mt-2 text-sm text-red-600">{error}</p>}
      </Card>

      {availability.length > 0 && (
        <Card>
          <h2 className="mb-2 text-lg font-semibold">Availability</h2>
          <ul className="space-y-2">
            {availability.map((slot) => (
              <li key={`${slot.providerScheduleId}-${slot.startTime}`} className="flex items-center justify-between rounded-lg border border-slate-100 px-3 py-2">
                <span>
                  {new Date(slot.startTime).toLocaleString()} → {new Date(slot.endTime).toLocaleTimeString()}
                </span>
                <span className={clsx('text-sm font-medium', slot.isBooked ? 'text-red-600' : 'text-emerald-600')}>
                  {slot.isBooked ? 'Booked' : 'Open'}
                </span>
              </li>
            ))}
          </ul>
        </Card>
      )}
    </main>
  );
}

type AvailabilitySlotDto = {
  providerScheduleId: string;
  departmentId: string;
  startTime: string;
  endTime: string;
  isBooked: boolean;
};

interface TextFieldProps extends React.InputHTMLAttributes<HTMLInputElement> {
  label: string;
}

function TextField({ label, ...props }: TextFieldProps) {
  return (
    <label className="flex flex-col gap-1 text-sm text-slate-700">
      <span>{label}</span>
      <input {...props} className="rounded-lg border border-slate-200 px-3 py-2 text-base" />
    </label>
  );
}
