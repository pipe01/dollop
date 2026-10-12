<template>
  <div class="size-full gap-2 grid grid-rows-[70px_1fr_70px] p-2">
    <div></div>

    <div class="grid grid-cols-[auto_1fr_auto] gap-2">
      <ResizablePanel side="left" :max-size="400"></ResizablePanel>
      <Panel side="center"></Panel>
      <ResizablePanel side="right" :max-size="400"></ResizablePanel>
    </div>

    <div class="grid grid-cols-[1fr_auto_1fr]">
      <div></div>
      <div class="flex flex-col justify-center items-center">
        <div class="flex gap-5 items-center">
          <FontAwesomeIcon :icon="faShuffle" class="text-[#b3b3b3]" />
          <FontAwesomeIcon :icon="faBackwardStep" class="text-[#b3b3b3]" />
          <PlayPauseButton />
          <FontAwesomeIcon :icon="faForwardStep" class="text-[#b3b3b3]" />
          <FontAwesomeIcon :icon="faRepeat" class="text-[#b3b3b3]" />
        </div>

        <TimeBar class="w-80" />
      </div>
      <div></div>
    </div>
  </div>
</template>

<script setup lang="ts">
import Panel from '@/components/Panel.vue';
import ResizablePanel from '@/components/ResizablePanel.vue';
import PlayPauseButton from '../components/PlayPauseButton.vue';
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome';
import { faBackwardStep } from '@fortawesome/free-solid-svg-icons/faBackwardStep';
import { faForwardStep } from '@fortawesome/free-solid-svg-icons/faForwardStep';
import { faShuffle } from '@fortawesome/free-solid-svg-icons/faShuffle';
import { faRepeat } from '@fortawesome/free-solid-svg-icons/faRepeat';
import TimeBar from '../components/TimeBar.vue';

</script>
