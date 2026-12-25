import type {NextConfig} from 'next';

const isVinextBuild = process.env.VINEXT_BUILD === '1';

const nextConfig: NextConfig = {
  // The standalone Node.js output is for the existing Next.js/Vercel build.
  // vinext produces Cloudflare Build Output itself and must not run Next's
  // standalone-output finalizer against the Vite/Cloudflare directory.
  ...(isVinextBuild ? {} : { output: 'standalone' as const }),
  serverExternalPackages: ['pg', 'firebase-admin'],
  reactStrictMode: true,
  devIndicators: false,
  eslint: {
    ignoreDuringBuilds: true,
  },
  typescript: {
    ignoreBuildErrors: false,
  },
  // Allow access to remote image placeholder.
  images: {
    unoptimized: process.env.GITHUB_PAGES === 'true',
    remotePatterns: [
      {
        protocol: 'https',
        hostname: 'picsum.photos',
        port: '',
        pathname: '/**', // This allows any path under the hostname
      },
    ],
  },
  experimental: {
    cpus: 1,
    workerThreads: false,
  },
  transpilePackages: ['motion'],
  webpack: (config, {dev}) => {
    // HMR is disabled in AI Studio via DISABLE_HMR env var.
    // Do not modify—file watching is disabled to prevent flickering during agent edits.
    if (dev && process.env.DISABLE_HMR === 'true') {
      config.watchOptions = {
        ignored: /.*/,
      };
    }
    return config;
  },
};

export default nextConfig;
