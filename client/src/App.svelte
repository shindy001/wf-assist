<script>
  import "./app.css";
  import { Toaster } from "$lib/components/ui/toaster";
  import { connectToMessageHub, getWorkflowExecutions } from "$lib/serverMessageHub";
  import HiddenResources from "$lib/HiddenResources.svelte";
  import Router from "svelte-spa-router";
  import routes from "./routes/routes";

  await connectToMessageHub();
  // TODO - remove console.log, its just temporary for message hub testing
  console.log(await getWorkflowExecutions());
</script>

<HiddenResources />
<Toaster />
<Router {routes} />
