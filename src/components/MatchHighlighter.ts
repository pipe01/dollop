import { defineComponent, h, VNode } from "vue";

export default defineComponent({
    props: {
        text: { type: String, required: true },
        query: String
    },
    setup(props) {
        return () => {
            const parts: (VNode | string)[] = [];

            if (props.query) {
                const text = props.text.toLowerCase();
                const query = props.query.toLowerCase();

                let i = 0;
                while (true) {
                    const matchStart = text.indexOf(query, i);

                    if (matchStart < 0) {
                        parts.push(props.text.substring(i));
                        break;
                    }

                    parts.push(props.text.substring(i, matchStart));
                    parts.push(h("mark", { class: "bg-blue-500 text-white" }, props.text.substring(matchStart, matchStart + query.length)));

                    i = matchStart + props.query.length;
                }
            } else {
                parts.push(props.text);
            }

            return parts;
        };
    }
});
