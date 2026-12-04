const previews = import.meta.glob("../../images/projects/*.png", {
  eager: true,
  query: "?url",
  import: "default",
});

export default function ProjectPreview({ project, loading }) {
  const source = previews[`../../images/projects/${project.imageFileName}`];

  return source ? (
    <img
      className="project-preview"
      src={source}
      alt={`Concept preview of ${project.title}`}
      decoding="async"
      loading={loading}
    />
  ) : null;
}
