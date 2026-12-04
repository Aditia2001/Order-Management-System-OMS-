import axiosInstance from "../api/axiosInstance";

const customerService = {
  getAll: async () => {
    const response = await axiosInstance.get("/customers");

    return response.data.data;
  },
};

export default customerService;
