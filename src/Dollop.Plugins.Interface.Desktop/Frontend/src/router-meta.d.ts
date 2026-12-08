import "vue-router";

declare module "vue-router" {
  interface RouteMeta {
    hideLeftDashboardPanel?: boolean;
    requiresFinder?: boolean;
  }
}

export {};
