import axiosInstance from "../api/axiosInstance";

const authService = {
  login: async (credentials) => {
    const response = await axiosInstance.post("/auth/login", credentials);

    return response.data;
  },

  getCurrentUser: async () => {
    const response = await axiosInstance.get("/auth/me");

    return response.data;
  },
};

export default authService;
