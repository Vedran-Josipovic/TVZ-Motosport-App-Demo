/** @type {import('next').NextConfig} */
const nextConfig = {
  // standalone output only for Docker builds; Vercel manages output itself
  ...(process.env.STANDALONE_BUILD === 'true' && { output: 'standalone' }),
};

export default nextConfig;
