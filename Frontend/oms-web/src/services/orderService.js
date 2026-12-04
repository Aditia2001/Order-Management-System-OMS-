import axiosInstance from "../api/axiosInstance";

const orderService = {
  getAll: async (params = {}) => {
    const response = await axiosInstance.get("/orders", {
      params,
    });

    return response.data.data;
  },

  getById: async (id) => {
    const response = await axiosInstance.get(`/orders/${id}`);

    return response.data.data;
  },

  create: async (data, idempotencyKey) => {
    const response = await axiosInstance.post("/orders", data, {
      headers: {
        "Idempotency-Key": idempotencyKey,
      },
    });

    return response.data.data;
  },

  updateStatus: async (id, data) => {
    const response = await axiosInstance.patch(`/orders/${id}/status`, data);

    return response.data.data;
  },
};

export default orderService;
