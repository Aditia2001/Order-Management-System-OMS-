import { useEffect, useRef, useState } from "react";
import {
  X,
  RefreshCw,
  CheckCircle,
  Truck,
  PackageCheck,
  XCircle,
} from "lucide-react";

import orderService from "../services/orderService";
import OrderStatusBadge from "./OrderStatusBadge";

import formatCurrency from "../utils/formatCurrency";
import formatDate from "../utils/formatDate";

const availableActions = {
  Pending: [
    {
      status: "Confirmed",
      label: "Confirm Order",
      icon: CheckCircle,
    },
    {
      status: "Cancelled",
      label: "Cancel Order",
      icon: XCircle,
    },
  ],

  Confirmed: [
    {
      status: "Shipped",
      label: "Ship Order",
      icon: Truck,
    },
    {
      status: "Cancelled",
      label: "Cancel Order",
      icon: XCircle,
    },
  ],

  Shipped: [
    {
      status: "Delivered",
      label: "Deliver Order",
      icon: PackageCheck,
    },
  ],

  Delivered: [],
  Cancelled: [],
};

export default function OrderDetailModal({ orderId, onClose, onSuccess }) {
  const [order, setOrder] = useState(null);
  const [loading, setLoading] = useState(true);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const [error, setError] = useState("");
  const [successMessage, setSuccessMessage] = useState("");
  const [refreshKey, setRefreshKey] = useState(0);

  const submittingRef = useRef(false);

  // Load order detail
  useEffect(() => {
    let active = true;

    const loadOrder = async () => {
      try {
        const data = await orderService.getById(orderId);

        if (active) {
          setOrder(data);
        }
      } catch (err) {
        if (active) {
          setError(
            err.response?.data?.message || "Failed to load order detail.",
          );

          setOrder(null);
        }
      } finally {
        if (active) {
          setLoading(false);
        }
      }
    };

    loadOrder();

    return () => {
      active = false;
    };
  }, [orderId, refreshKey]);

  // Refresh order detail
  const handleRefresh = () => {
    setError("");
    setSuccessMessage("");
    setLoading(true);
    setRefreshKey((previous) => previous + 1);
  };

  // Update order status
  const handleUpdateStatus = async (newStatus) => {
    if (!order || submittingRef.current || loading) {
      return;
    }

    const confirmed = window.confirm(
      `Are you sure you want to change this order status to ${newStatus}?`,
    );

    if (!confirmed) {
      return;
    }

    submittingRef.current = true;

    setIsSubmitting(true);
    setError("");
    setSuccessMessage("");

    try {
      const payload = {
        status: newStatus,
        rowVersion: order.rowVersion,
      };

      await orderService.updateStatus(orderId, payload);

      setSuccessMessage(`Order status successfully changed to ${newStatus}.`);

      // Reload detail to obtain the latest RowVersion
      setLoading(true);
      setRefreshKey((previous) => previous + 1);

      // Refresh parent order list
      onSuccess();
    } catch (err) {
      const statusCode = err.response?.status;

      if (statusCode === 409) {
        setError(
          "This order has been modified by another request. The latest order data will be loaded. Please review it before trying again.",
        );

        // Reload latest order data
        setLoading(true);
        setRefreshKey((previous) => previous + 1);

        onSuccess();
      } else {
        setError(
          err.response?.data?.message || "Failed to update order status.",
        );
      }
    } finally {
      submittingRef.current = false;
      setIsSubmitting(false);
    }
  };

  const actions = order ? availableActions[order.status] || [] : [];

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4">
      <div
        role="dialog"
        aria-modal="true"
        aria-labelledby="order-detail-title"
        className="flex max-h-[90vh] w-full max-w-4xl flex-col overflow-hidden rounded-xl bg-white shadow-xl"
      >
        {/* Modal Header */}
        <div className="flex items-center justify-between border-b border-slate-200 px-6 py-5">
          <div>
            <h2
              id="order-detail-title"
              className="text-xl font-bold text-slate-900"
            >
              Order Detail
            </h2>

            <p className="mt-1 text-sm text-slate-500">
              View order information and manage status.
            </p>
          </div>

          <button
            type="button"
            onClick={onClose}
            disabled={isSubmitting}
            aria-label="Close order detail"
            className="rounded-lg p-2 text-slate-500 hover:bg-slate-100 disabled:opacity-50"
          >
            <X size={22} />
          </button>
        </div>

        {/* Modal Body */}
        <div className="flex-1 space-y-6 overflow-y-auto p-6">
          {/* Error Message */}
          {error && (
            <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
              {error}
            </div>
          )}

          {/* Success Message */}
          {successMessage && (
            <div className="rounded-lg border border-green-200 bg-green-50 px-4 py-3 text-sm text-green-700">
              {successMessage}
            </div>
          )}

          {loading ? (
            <div className="flex items-center justify-center gap-3 py-16 text-slate-500">
              <RefreshCw size={20} className="animate-spin" />
              Loading order detail...
            </div>
          ) : !order ? (
            <div className="py-12 text-center text-slate-500">
              Order detail is unavailable.
            </div>
          ) : (
            <>
              {/* Order Information */}
              <div className="rounded-lg border border-slate-200 bg-slate-50 p-5">
                <div className="mb-5 flex flex-wrap items-center justify-between gap-3">
                  <h3 className="font-semibold text-slate-900">
                    Order Information
                  </h3>

                  <OrderStatusBadge status={order.status} />
                </div>

                <div className="grid grid-cols-1 gap-5 sm:grid-cols-2">
                  {/* Order Code */}
                  <div className="sm:col-span-2">
                    <p className="text-sm text-slate-500">Order Code</p>

                    <p className="mt-1 break-all font-medium text-blue-600">
                      {order.code}
                    </p>
                  </div>

                  {/* Customer */}
                  <div>
                    <p className="text-sm text-slate-500">Customer</p>

                    <p className="mt-1 font-medium text-slate-800">
                      {order.customerName}
                    </p>
                  </div>

                  {/* Order Date */}
                  <div>
                    <p className="text-sm text-slate-500">Order Date</p>

                    <p className="mt-1 font-medium text-slate-800">
                      {formatDate(order.createdAt)}
                    </p>
                  </div>

                  {/* Shipping Address */}
                  <div className="sm:col-span-2">
                    <p className="text-sm text-slate-500">Shipping Address</p>

                    <p className="mt-1 whitespace-pre-wrap text-slate-800">
                      {order.shippingAddress}
                    </p>
                  </div>
                </div>
              </div>

              {/* Order Items */}
              <div>
                <h3 className="mb-4 font-semibold text-slate-900">
                  Order Items
                </h3>

                <div className="overflow-x-auto rounded-lg border border-slate-200">
                  <table className="w-full whitespace-nowrap text-left text-sm">
                    <thead className="bg-slate-50 text-slate-600">
                      <tr>
                        <th className="px-4 py-3">No.</th>

                        <th className="px-4 py-3">Product</th>

                        <th className="px-4 py-3 text-center">Quantity</th>

                        <th className="px-4 py-3 text-right">Unit Price</th>

                        <th className="px-4 py-3 text-right">Subtotal</th>
                      </tr>
                    </thead>

                    <tbody className="divide-y divide-slate-100">
                      {(order.items || []).map((item, index) => (
                        <tr key={item.id ?? item.productId}>
                          <td className="px-4 py-4 text-slate-500">
                            {index + 1}
                          </td>

                          <td className="px-4 py-4">
                            <p className="font-medium text-slate-800">
                              {item.productName}
                            </p>

                            <p className="mt-1 text-xs text-slate-500">
                              {item.productCode}
                            </p>
                          </td>

                          <td className="px-4 py-4 text-center">
                            {item.quantity}
                          </td>

                          <td className="px-4 py-4 text-right">
                            {formatCurrency(item.unitPrice)}
                          </td>

                          <td className="px-4 py-4 text-right font-medium">
                            {formatCurrency(
                              item.subtotal ?? item.quantity * item.unitPrice,
                            )}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>

              {/* Total Amount */}
              <div className="flex items-center justify-between rounded-lg border border-blue-100 bg-blue-50 p-5">
                <span className="font-semibold text-slate-700">
                  Total Amount
                </span>

                <span className="text-xl font-bold text-blue-700">
                  {formatCurrency(order.totalAmount)}
                </span>
              </div>

              {/* Terminal Status Information */}
              {actions.length === 0 && (
                <div className="rounded-lg border border-slate-200 bg-slate-50 p-4 text-sm text-slate-600">
                  This order is {order.status.toLowerCase()}. No further status
                  changes are available.
                </div>
              )}
            </>
          )}
        </div>

        {/* Modal Footer */}
        <div className="flex flex-wrap items-center justify-between gap-3 border-t border-slate-200 px-6 py-4">
          {/* Refresh Button */}
          <button
            type="button"
            onClick={handleRefresh}
            disabled={loading || isSubmitting}
            className="flex items-center gap-2 rounded-lg border border-slate-300 px-4 py-2.5 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
          >
            <RefreshCw size={16} />
            Refresh
          </button>

          <div className="flex flex-wrap items-center gap-3">
            {/* Close Button */}
            <button
              type="button"
              onClick={onClose}
              disabled={isSubmitting}
              className="rounded-lg border border-slate-300 px-4 py-2.5 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
            >
              Close
            </button>

            {/* Dynamic Status Buttons */}
            {!loading &&
              actions.map((action) => {
                const Icon = action.icon;

                const isCancel = action.status === "Cancelled";

                return (
                  <button
                    key={action.status}
                    type="button"
                    onClick={() => handleUpdateStatus(action.status)}
                    disabled={isSubmitting}
                    className={`flex items-center gap-2 rounded-lg px-4 py-2.5 text-sm font-medium text-white disabled:opacity-50 ${
                      isCancel
                        ? "bg-red-600 hover:bg-red-700"
                        : "bg-blue-600 hover:bg-blue-700"
                    }`}
                  >
                    <Icon size={18} />

                    {isSubmitting ? "Processing..." : action.label}
                  </button>
                );
              })}
          </div>
        </div>
      </div>
    </div>
  );
}
