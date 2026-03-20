'use client';

import { useEffect, useState } from 'react';
import Link from 'next/link';
import { events, EventSummary, statusLabel } from '@/lib/api';

export default function DashboardPage() {

  const [myEvents, setMyEvents] = useState<EventSummary[]>([]);
  const [fetching, setFetching] = useState(true);

  useEffect(() => {
    events.myEvents()
      .then(r => setMyEvents(r.items))
      .catch(() => {})
      .finally(() => setFetching(false));
  }, []);

  if (fetching) return <div className="text-center py-12 text-gray-600">Loading...</div>;

  const statusColors: Record<string, string> = {
    draft: 'bg-yellow-200 text-yellow-900',
    published: 'bg-green-200 text-green-900',
    registrationopen: 'bg-green-200 text-green-900',
    registration_open: 'bg-green-200 text-green-900',
    registrationclosed: 'bg-gray-200 text-gray-800',
    registration_closed: 'bg-gray-200 text-gray-800',
    resultspublished: 'bg-purple-200 text-purple-900',
    results_published: 'bg-purple-200 text-purple-900',
    cancelled: 'bg-red-200 text-red-900',
  };

  return (
    <div className="max-w-5xl mx-auto">
      <div className="flex items-center justify-between mb-8">
        <div>
          <h1 className="text-3xl font-bold text-gray-900">Organiser Dashboard</h1>
          <p className="text-gray-600 mt-1">Manage your events</p>
        </div>
        <Link
          href="/dashboard/events/new"
          className="bg-blue-600 text-white px-5 py-2.5 rounded-lg font-medium hover:bg-blue-700"
        >
          + New Event
        </Link>
      </div>

      {myEvents.length === 0 ? (
        <div className="bg-white rounded-xl border border-gray-200 p-12 text-center">
          <p className="text-gray-700 text-lg mb-4">You haven&apos;t created any events yet.</p>
          <Link
            href="/dashboard/events/new"
            className="bg-blue-600 text-white px-6 py-3 rounded-lg font-medium hover:bg-blue-700 inline-block"
          >
            Create your first event
          </Link>
        </div>
      ) : (
        <div className="bg-white rounded-xl border border-gray-200 overflow-hidden">
          <table className="w-full text-sm">
            <thead className="bg-gray-50 border-b border-gray-200">
              <tr>
                <th className="text-left px-6 py-3 font-medium text-gray-700">Event</th>
                <th className="text-left px-6 py-3 font-medium text-gray-700">Type</th>
                <th className="text-left px-6 py-3 font-medium text-gray-700">Date</th>
                <th className="text-left px-6 py-3 font-medium text-gray-700">Capacity</th>
                <th className="text-left px-6 py-3 font-medium text-gray-700">Status</th>
                <th className="px-6 py-3"></th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100">
              {myEvents.map(ev => (
                <tr key={ev.id} className="hover:bg-gray-50">
                  <td className="px-6 py-4 font-medium text-gray-900">{ev.name}</td>
                  <td className="px-6 py-4 text-gray-700">{ev.eventType}</td>
                  <td className="px-6 py-4 text-gray-700">
                    {new Date(ev.startsAt).toLocaleDateString('en-GB', { day: 'numeric', month: 'short', year: 'numeric' })}
                  </td>
                  <td className="px-6 py-4 text-gray-700">{ev.confirmedCount} / {ev.maxCapacity}</td>
                  <td className="px-6 py-4">
                    <span className={`text-xs font-medium px-2.5 py-0.5 rounded-full ${statusColors[ev.status.toLowerCase()] || 'bg-gray-200 text-gray-800'}`}>
                      {statusLabel(ev.status)}
                    </span>
                  </td>
                  <td className="px-6 py-4 text-right">
                    <Link
                      href={`/dashboard/events/${ev.id}`}
                      className="text-blue-700 hover:text-blue-800 font-medium"
                    >
                      Manage →
                    </Link>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
